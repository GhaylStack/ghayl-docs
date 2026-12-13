using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class CreateLetterCommandHandler(WorkflowWriter writer) : ICommandHandler<CreateLetterCommand, Guid>
{
    public ValueTask<Guid> Handle(CreateLetterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ct = cancellationToken;
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            string tenant = writer.Access.Tenant;
            var actor = writer.Access.Actor;
            var path = await db.Definitions.SingleOrDefaultAsync(d => d.TenantId == tenant &&
                d.Id == command.VersionId, ct).ConfigureAwait(false) ?? throw WorkflowWriter.Missing();
            await writer.Access.RequireAsync(path.UnitId, P.Request, ct).ConfigureAwait(false);
            var previous = await db.Letters.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenant &&
                x.RequesterId == actor && x.SubmissionKey == command.SubmissionKey, ct).ConfigureAwait(false);
            if (previous is not null)
            {
                var existing = await db.Requests.AsNoTracking().SingleAsync(r => r.TenantId == tenant &&
                    r.Id == previous.RequestId, ct).ConfigureAwait(false);
                if (existing.VersionId != path.Id || existing.RequesterId != actor || existing.Subject != command.Subject.Trim() ||
                    previous.Party != command.Party ||
                    previous.Reference != command.Reference ||
                    previous.Due != command.Due ||
                    previous.ReplyTo != command.ReplyTo)
                    throw WorkflowWriter.Conflict();
                return existing.Id;
            }
            if (!path.Active) throw WorkflowWriter.Conflict();
            if (command.ReplyTo is Guid parent)
            {
                var original = await (from letter in db.Letters.AsNoTracking()
                    join source in db.Requests.AsNoTracking() on letter.RequestId equals source.Id
                    where letter.Id == parent && letter.TenantId == tenant && source.TenantId == tenant
                        && letter.ReplyTo == null && source.Status == "Approved" && source.UnitId == path.UnitId
                    select source).SingleOrDefaultAsync(ct).ConfigureAwait(false);
                if (original is null || !await writer.Access.CanReadAsync(original, ct).ConfigureAwait(false))
                    throw WorkflowWriter.Missing();
            }
            var request = new WorkflowRequest
            {
                TenantId = tenant, UnitId = path.UnitId, RequesterId = actor, VersionId = path.Id,
                Subject = command.Subject.Trim(), SourceType = "GhaylDocs"
            };
            var record = new Letter
            {
                TenantId = tenant, RequestId = request.Id, RequesterId = actor, SubmissionKey = command.SubmissionKey,
                Party = command.Party,
                Reference = command.Reference,
                Due = command.Due,
                ReplyTo = command.ReplyTo
            };
            request.SourceId = record.Id.ToString();
            db.Requests.Add(request);
            db.Letters.Add(record);
            writer.Record(request, "Create", "Draft");
            return request.Id;
        }, cancellationToken);
    }
}
