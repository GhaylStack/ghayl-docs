using GhaylDocs.Modules.Organizations.Contracts;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class CreateLetterCommandHandler(WorkflowWriter writer, IOrganizationParticipants organizations) : ICommandHandler<CreateLetterCommand, Guid>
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
            var outgoing = command.Outgoing || command.ReplyTo.HasValue;
            var previous = await db.Letters.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenant &&
                x.RequesterId == actor && x.SubmissionKey == command.SubmissionKey, ct).ConfigureAwait(false);
            if (previous is not null)
            {
                var existing = await db.Requests.AsNoTracking().SingleAsync(r => r.TenantId == tenant &&
                    r.Id == previous.RequestId, ct).ConfigureAwait(false);
                if (existing.VersionId != path.Id || existing.RequesterId != actor || existing.Subject != command.Subject.Trim() ||
                    previous.Outgoing != outgoing || previous.Classification != command.Classification ||
                    previous.ResponseRequired != command.ResponseRequired ||
                    previous.Party != command.Party ||
                    previous.Reference != command.Reference ||
                    previous.Due != command.Due ||
                    previous.ReplyTo != command.ReplyTo)
                    throw WorkflowWriter.Conflict();
                return existing.Id;
            }
            if (!path.Active) throw WorkflowWriter.Conflict();
            var root = await organizations.FindActiveRootAsync(path.UnitId, P.Request, ct).ConfigureAwait(false)
                ?? throw WorkflowWriter.Missing();
            if (command.ReplyTo is Guid parent)
            {
                var original = await (from letter in db.Letters.AsNoTracking()
                    join source in db.Requests.AsNoTracking() on letter.RequestId equals source.Id
                    where letter.Id == parent && letter.TenantId == tenant && source.TenantId == tenant
                        && (letter.RegisterRootId == null || letter.RegisterRootId == root)
                        && !letter.Outgoing && !letter.Closed && source.Status == "Approved" && source.UnitId == path.UnitId
                    select source).SingleOrDefaultAsync(ct).ConfigureAwait(false);
                if (original is null || !await writer.Access.CanReadAsync(original, ct).ConfigureAwait(false))
                    throw WorkflowWriter.Missing();
            }
            var request = new WorkflowRequest
            {
                TenantId = tenant, UnitId = path.UnitId, RequesterId = actor, VersionId = path.Id,
                Subject = command.Subject.Trim(), SourceType = "GhaylDocs"
            };
            // WorkflowWriter holds the tenant advisory lock through commit.
            var year = RegisterText.Year(writer.Now);
            var letters = db.Letters.Where(x => x.TenantId == tenant);
            var register = letters.Where(x => x.RegisterRootId == root);
            // Keep the label short enough for Code 39. Codes are stable across years and directions.
            var code = await register.Select(x => x.RegisterCode).FirstOrDefaultAsync(ct).ConfigureAwait(false)
                ?? checked((await letters.MaxAsync(x => x.RegisterCode, ct).ConfigureAwait(false) ?? 0) + 1);
            var last = await register.Where(x => x.RegisterYear == year && x.Outgoing == outgoing)
                .MaxAsync(x => (int?)x.Sequence, ct).ConfigureAwait(false);
            var sequence = checked((last ?? 0) + 1);
            var prefix = outgoing ? "OUT" : "IN";
            var number = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{prefix}-{code:D3}-{year:D4}-{sequence:D6}");
            var record = new Letter
            {
                TenantId = tenant, RequestId = request.Id, RequesterId = actor, SubmissionKey = command.SubmissionKey,
                RegisterRootId = root, RegisterCode = code,
                Number = number, RegisterYear = year, Sequence = sequence, Outgoing = outgoing,
                Classification = command.Classification, ResponseRequired = command.ResponseRequired,
                SearchText = RegisterText.Normalize($"{number} {request.Subject} {command.Party} {command.Reference} {command.Classification}"),
                Party = command.Party,
                Reference = command.Reference,
                Due = command.Due,
                ReplyTo = command.ReplyTo
            };
            record.SearchText += " " + RegisterText.Normalize(record.Id.ToString());
            request.SourceId = record.Id.ToString();
            db.Requests.Add(request);
            db.Letters.Add(record);
            writer.Record(request, "Create", "Draft");
            return request.Id;
        }, cancellationToken);
    }
}
