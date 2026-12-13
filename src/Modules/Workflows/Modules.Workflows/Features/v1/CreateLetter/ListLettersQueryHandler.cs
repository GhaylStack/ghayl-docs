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
            rows = rows.Where(x => x.Request.RequesterId == access.Actor);

        var result = new List<LetterDto>();
        foreach (var row in await rows.OrderByDescending(x => x.Request.Id).Take(100)
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        {
            if (!await access.CanReadAsync(row.Request, cancellationToken).ConfigureAwait(false)) continue;
            result.Add(new LetterDto(row.Record.Id, WorkflowProjection.Request(row.Request),
                row.Record.Party, row.Record.Reference, row.Record.Due, row.Record.ReplyTo));
        }
        if (query.RequestId.HasValue && result.Count == 0) throw WorkflowWriter.Missing();
        return result;
    }
}
