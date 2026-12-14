using FluentValidation;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Data;
using GhaylDocs.Modules.Organizations.Contracts;
using GhaylDocs.Modules.Workflows.Contracts;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class ListLettersQueryHandler(WorkflowsDbContext db, WorkflowAccess access, IOrganizationParticipants organizations, TimeProvider clock)
    : IQueryHandler<ListLettersQuery, IReadOnlyList<LetterDto>>
{
    public async ValueTask<IReadOnlyList<LetterDto>> Handle(ListLettersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string tenant = access.Tenant;
        var rows = from record in db.Letters.AsNoTracking()
                   join request in db.Requests.AsNoTracking() on record.RequestId equals request.Id
                   where record.TenantId == tenant && request.TenantId == tenant
                   select new { Record = record, Request = request };
        if (query.RequestId is Guid id)
            rows = rows.Where(x => x.Request.Id == id);
        else
        {
            var actor = access.Actor;
            if (!await access.ActiveUserAsync(actor, cancellationToken).ConfigureAwait(false)) return [];
            var units = await organizations.ListActiveUnitsAsync(WorkflowPermissions.Request, cancellationToken).ConfigureAwait(false);
            var allowed = units.Select(u => u.Id).ToArray();
            rows = rows.Where(x => allowed.Contains(x.Request.UnitId) && (x.Request.RequesterId == actor ||
                (x.Record.ReferredTo == actor && x.Request.Status == "Approved")));
            if (query.UnitId is Guid unit) rows = rows.Where(x => x.Request.UnitId == unit);
            if (query.Outgoing is bool outgoing) rows = rows.Where(x => x.Record.Outgoing == outgoing);
            if (query.OverdueBefore is DateOnly day)
                rows = rows.Where(x => !x.Record.Closed && x.Record.Due < day &&
                    x.Request.Status != "Cancelled" && x.Request.Status != "Rejected" &&
                    (x.Request.Status != "Approved" || x.Record.ResponseRequired));
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                if (query.Search.Length > 240) throw WorkflowWriter.Conflict();
                var term = RegisterText.Normalize(query.Search);
                Guid? parent = Guid.TryParse(term, out var parsed) ? parsed : null;
                // A scanned label must never return a different record that mentions this number.
                rows = RegisterText.NumberPattern().IsMatch(term)
                    ? rows.Where(x => x.Record.Number == term)
                    : rows.Where(x => x.Record.SearchText.Contains(term) ||
                    (parent.HasValue && x.Record.ReplyTo == parent && db.Letters.Any(l => l.TenantId == tenant &&
                        l.Id == parent && (l.RequesterId == actor || l.ReferredTo == actor))) ||
                    db.Attachments.Any(a => a.TenantId == tenant && a.RequestId == x.Request.Id &&
                        a.OcrText != null && a.OcrText.Contains(term)));
            }
        }

        var result = new List<LetterDto>();
        foreach (var row in await rows.OrderByDescending(x => x.Request.Id).Take(100)
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        {
            if (query.RequestId.HasValue && !await access.CanReadAsync(row.Request, cancellationToken).ConfigureAwait(false)) continue;
            var record = row.Record;
            // Reading an outgoing request alone never grants access to its incoming parent.
            Guid? parentId = null;
            string? parentNumber = null;
            DateOnly? parentDue = null;
            if (record.ReplyTo is Guid incoming)
            {
                var source = await (from l in db.Letters.AsNoTracking()
                    join r in db.Requests.AsNoTracking() on l.RequestId equals r.Id
                    where l.TenantId == tenant && r.TenantId == tenant && l.Id == incoming &&
                          r.UnitId == row.Request.UnitId && r.Status == "Approved"
                    select new { Request = r, l.Number, l.Due }).SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
                if (source != null && await access.CanReadAsync(source.Request, cancellationToken).ConfigureAwait(false))
                {
                    parentId = incoming;
                    parentNumber = source.Number;
                    parentDue = source.Due;
                }
            }
            var versions = new List<LetterVersionDto>();
            if (query.RequestId.HasValue)
                versions = await db.Attachments.Where(a => a.TenantId == tenant && a.RequestId == record.RequestId &&
                    a.LetterVersion != null).OrderBy(a => a.LetterVersion)
                    .Select(a => new LetterVersionDto(a.FileId, a.LetterVersion!.Value, a.Digest!, a.OcrText != null))
                    .ToListAsync(cancellationToken).ConfigureAwait(false);
            result.Add(new LetterDto(row.Record.Id, WorkflowProjection.Request(row.Request),
                row.Record.Party, row.Record.Reference, row.Record.Due, parentId, record.Number, record.Classification,
                record.Outgoing, record.ResponseRequired, record.ReferredTo, record.Acknowledged, record.Closed, versions, parentNumber, parentDue,
                query.RequestId.HasValue && row.Request.Status == "Approved"
                    ? await RecordsPolicy.ReadAsync(db, access, row.Request, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false)
                    : null));
        }
        if (query.RequestId.HasValue && result.Count == 0) throw WorkflowWriter.Missing();
        return result;
    }
}

public sealed class ListLettersQueryValidator : AbstractValidator<ListLettersQuery>
{
    public ListLettersQueryValidator()
    {
        RuleFor(x => x.RequestId).NotEqual(Guid.Empty);
        RuleFor(x => x.UnitId).NotEqual(Guid.Empty);
        RuleFor(x => x.Search).MaximumLength(240);
    }
}
