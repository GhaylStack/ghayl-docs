using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class ListLettersQueryHandler(WorkflowsDbContext db, WorkflowAccess access)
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
            rows = rows.Where(x => x.Request.RequesterId == actor || x.Record.ReferredTo == actor);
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
                rows = rows.Where(x => x.Record.SearchText.Contains(term));
            }
        }

        var result = new List<LetterDto>();
        foreach (var row in await rows.OrderByDescending(x => x.Request.Id).Take(100)
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        {
            if (!await access.CanReadAsync(row.Request, cancellationToken).ConfigureAwait(false)) continue;
            var record = row.Record;
            var versions = new List<LetterVersionDto>();
            if (query.RequestId.HasValue)
                versions = await db.Attachments.Where(a => a.TenantId == tenant && a.RequestId == record.RequestId &&
                    a.LetterVersion != null).OrderBy(a => a.LetterVersion)
                    .Select(a => new LetterVersionDto(a.FileId, a.LetterVersion!.Value, a.Digest!))
                    .ToListAsync(cancellationToken).ConfigureAwait(false);
            result.Add(new LetterDto(row.Record.Id, WorkflowProjection.Request(row.Request),
                row.Record.Party, row.Record.Reference, row.Record.Due, record.ReplyTo, record.Number, record.Classification,
                record.Outgoing, record.ResponseRequired, record.ReferredTo, record.Acknowledged, record.Closed, versions));
        }
        if (query.RequestId.HasValue && result.Count == 0) throw WorkflowWriter.Missing();
        return result;
    }
}
