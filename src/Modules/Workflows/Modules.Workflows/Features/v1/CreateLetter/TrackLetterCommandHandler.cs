using FluentValidation;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class TrackLetterCommandValidator : AbstractValidator<TrackLetterCommand>
{
    public TrackLetterCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ExpectedRevision).GreaterThan(0);
        RuleFor(x => x.Action).Must(a => a is "Refer" or "Acknowledge" or "Close");
        RuleFor(x => x.Reason).MaximumLength(500);
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Action == "Close");
        RuleFor(x => x.Recipient).NotNull().NotEqual(Guid.Empty).When(x => x.Action == "Refer");
    }
}

public sealed class TrackLetterCommandHandler(WorkflowWriter writer) : ICommandHandler<TrackLetterCommand, Guid>
{
    public ValueTask<Guid> Handle(TrackLetterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ct = cancellationToken;
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var access = writer.Access;
            var tenant = access.Tenant;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == command.Id && r.TenantId == tenant &&
                r.SourceType == "GhaylDocs", ct).ConfigureAwait(false) ?? throw WorkflowWriter.Missing();
            var letter = await db.Letters.SingleAsync(l => l.RequestId == command.Id && l.TenantId == tenant, ct).ConfigureAwait(false);
            var acknowledge = command.Action == "Acknowledge";
            if ((acknowledge ? letter.ReferredTo : request.RequesterId) != access.Actor) throw WorkflowWriter.Missing();
            await access.RequireAsync(request.UnitId, P.Request, ct).ConfigureAwait(false);
            // A retry of the acknowledgment may arrive after the first response was lost.
            if (acknowledge && letter.Acknowledged && command.ExpectedRevision == request.Revision - 1 &&
                await db.Decisions.AnyAsync(d => d.TenantId == tenant && d.RequestId == request.Id &&
                    d.Revision == request.Revision && d.Action == "Acknowledge" && d.ActorId == access.Actor, ct)
                    .ConfigureAwait(false)) return request.Id;
            if (letter.Closed || request.Status != "Approved" || request.Revision != command.ExpectedRevision)
                throw WorkflowWriter.Conflict();

            string? note = null;
            switch (command.Action)
            {
                case "Refer" when command.Recipient is Guid recipient && recipient != access.Actor:
                    if (!await access.HasAsync(recipient, request.UnitId, P.Request, ct).ConfigureAwait(false))
                        throw WorkflowWriter.Missing();
                    letter.ReferredTo = recipient;
                    letter.Acknowledged = false;
                    note = recipient.ToString();
                    break;
                case "Acknowledge" when !letter.Acknowledged:
                    letter.Acknowledged = true;
                    break;
                case "Close" when !string.IsNullOrWhiteSpace(command.Reason):
                    if (letter.ReferredTo.HasValue && !letter.Acknowledged) throw WorkflowWriter.Conflict();
                    var eligibleRecipient = letter.ReferredTo;
                    if (letter.ResponseRequired && eligibleRecipient is Guid user &&
                        !await access.HasAsync(user, request.UnitId, P.Request, ct).ConfigureAwait(false))
                        eligibleRecipient = null;
                    if (letter.ResponseRequired && !await (from reply in db.Letters
                        join r in db.Requests on reply.RequestId equals r.Id
                        where reply.TenantId == tenant && r.TenantId == tenant && reply.ReplyTo == letter.Id &&
                            r.UnitId == request.UnitId && r.Status == "Approved" && reply.Outgoing &&
                            (r.RequesterId == access.Actor || r.RequesterId == eligibleRecipient)
                        select r.Id).AnyAsync(ct).ConfigureAwait(false)) throw WorkflowWriter.Conflict();
                    letter.Closed = true;
                    note = command.Reason;
                    break;
                default:
                    throw WorkflowWriter.Conflict();
            }
            writer.Record(request, command.Action, request.Status, note);
            return request.Id;
        }, ct);
    }
}
