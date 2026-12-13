using GhaylDocs.Framework.Core.Exceptions;
using GhaylDocs.Modules.Files.Contracts.v1.Queries;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using GhaylDocs.Modules.Workflows.Domain;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Files.Contracts.v1.Commands;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Features.v1.AttachWorkflowFile;

public sealed class AttachWorkflowFileCommandHandler(WorkflowWriter writer, IMediator mediator) : ICommandHandler<AttachWorkflowFileCommand, Guid>
{
    public ValueTask<Guid> Handle(AttachWorkflowFileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken).ConfigureAwait(false)
                ?? throw WorkflowWriter.Missing();
            if (request.Status is not ("Draft" or "Returned") || !await writer.Access.OwnerAsync(request, cancellationToken).ConfigureAwait(false))
                throw new ForbiddenException();
            var file = await mediator.Send(new GetFileMetadataQuery(command.FileId), cancellationToken).ConfigureAwait(false);
            if (file.OwnerType != "WorkflowRequest" || file.OwnerId != request.Id || file.Visibility != Visibility.Private ||
                file.Status != FileAssetStatus.Available || file.DeletedOnUtc.HasValue) throw WorkflowWriter.Conflict();
            if (!await db.Attachments.AnyAsync(a => a.FileId == command.FileId, cancellationToken).ConfigureAwait(false))
            {
                var attachment = new WorkflowAttachment { TenantId = writer.Access.Tenant, RequestId = request.Id, FileId = command.FileId };
                if (request.SourceType == "GhaylDocs")
                {
                    if (command.ExpectedRevision != request.Revision || file.ScanStatus != 1) throw WorkflowWriter.Conflict();
                    attachment.Digest = await mediator.Send(new SealLetterCommand(command.FileId, request.Id), cancellationToken).ConfigureAwait(false);
                    attachment.LetterVersion = 1 + await db.Attachments.CountAsync(a => a.RequestId == request.Id &&
                        a.TenantId == writer.Access.Tenant, cancellationToken).ConfigureAwait(false);
                    writer.Record(request, "AttachVersion", request.Status, attachment.LetterVersion.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                db.Attachments.Add(attachment);
            }
            return request.Id;
        }, cancellationToken);
    }
}
