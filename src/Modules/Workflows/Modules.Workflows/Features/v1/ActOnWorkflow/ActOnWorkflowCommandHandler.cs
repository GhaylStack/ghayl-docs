using GhaylDocs.Framework.Core.Exceptions;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Files.Contracts.v1.Queries;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Features.v1.ActOnWorkflow;

public sealed class ActOnWorkflowCommandHandler(WorkflowWriter writer, IMediator mediator) : ICommandHandler<ActOnWorkflowCommand, Guid>
{
    public ValueTask<Guid> Handle(ActOnWorkflowCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken).ConfigureAwait(false)
                ?? throw WorkflowWriter.Missing();
            var version = await db.Definitions.SingleAsync(d => d.Id == request.VersionId, cancellationToken).ConfigureAwait(false);
            var path = WorkflowProjection.Definition(version);
            if (command.Action is "Submit" or "Cancel")
            {
                if (command.DelegationId.HasValue || !await writer.Access.OwnerAsync(request, cancellationToken).ConfigureAwait(false))
                    throw new ForbiddenException();
                if (request.Revision != command.ExpectedRevision) throw WorkflowWriter.Conflict();
                if (command.Action == "Submit" && request.Status is "Draft" or "Returned")
                {
                    if (request.SourceType == "GhaylDocs")
                    {
                        var fileId = await db.Attachments.Where(a => a.RequestId == request.Id && a.TenantId == writer.Access.Tenant)
                            .Where(a => a.Digest != null).OrderByDescending(a => a.LetterVersion).Select(a => a.FileId).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
                        if (fileId == Guid.Empty) throw WorkflowWriter.Conflict();
                        var file = await mediator.Send(new GetFileMetadataQuery(fileId), cancellationToken).ConfigureAwait(false);
                        if (file.OwnerType != "WorkflowRequest" || file.OwnerId != request.Id || file.Visibility != Visibility.Private ||
                            file.ScanStatus != 1 || file.Status != FileAssetStatus.Available || file.DeletedOnUtc.HasValue ||
                            !string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
                            throw WorkflowWriter.Conflict();
                    }
                    request.Step = 0;
                    writer.Record(request, "Submit", "Submitted", command.Comment);
                    writer.Record(request, "Queue", "Pending");
                }
                else if (command.Action == "Cancel" && request.Status is "Draft" or "Returned" or "Pending")
                    writer.Record(request, "Cancel", "Cancelled", command.Comment);
                else throw WorkflowWriter.Conflict();
            }
            else
            {
                if (request.Revision != command.ExpectedRevision || request.Status != "Pending")
                {
                    if (!await writer.Access.CanReadAsync(request, cancellationToken).ConfigureAwait(false)) throw new ForbiddenException();
                    throw WorkflowWriter.Conflict();
                }
                var authority = await writer.Access.ResolveAsync(writer.Access.Actor, request, path, command.DelegationId, cancellationToken)
                    .ConfigureAwait(false) ?? throw new ForbiddenException();
                string status = command.Action switch
                {
                    "Approve" => request.Step + 1 == path.Steps.Count ? "Approved" : "Pending",
                    "Return" => "Returned",
                    "Reject" => "Rejected",
                    _ => throw WorkflowWriter.Conflict()
                };
                writer.Record(request, command.Action, status, command.Comment, authority);
                if (status == "Pending") request.Step++;
            }
            await writer.NotifyAsync(request, version, command.Action, cancellationToken).ConfigureAwait(false);
            return request.Id;
        }, cancellationToken);
    }
}
