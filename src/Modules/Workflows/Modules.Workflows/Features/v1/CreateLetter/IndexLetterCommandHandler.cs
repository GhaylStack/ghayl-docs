using FluentValidation;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class IndexLetterCommandValidator : AbstractValidator<IndexLetterCommand>
{
    public IndexLetterCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FileId).NotEmpty();
        RuleFor(x => x.ExpectedRevision).GreaterThan(0);
        RuleFor(x => x.Digest).NotEmpty().Length(64);
        RuleFor(x => x.Text).NotEmpty().MaximumLength(32000).Must(t => t is not null && !t.Contains((char)0, StringComparison.Ordinal));
    }
}

public sealed class IndexLetterCommandHandler(WorkflowWriter writer) : ICommandHandler<IndexLetterCommand, Guid>
{
    public ValueTask<Guid> Handle(IndexLetterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ct = cancellationToken;
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var tenant = writer.Access.Tenant;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.TenantId == tenant &&
                r.Id == command.Id && r.SourceType == "GhaylDocs", ct).ConfigureAwait(false);
            if (request is null || !await writer.Access.OwnerAsync(request, ct).ConfigureAwait(false))
                throw WorkflowWriter.Missing();
            var version = await db.Attachments.SingleOrDefaultAsync(a => a.TenantId == tenant &&
                a.RequestId == command.Id && a.FileId == command.FileId && a.LetterVersion != null, ct)
                .ConfigureAwait(false) ?? throw WorkflowWriter.Missing();
            if (version.Digest != command.Digest || request.Status is not ("Draft" or "Returned"))
                throw WorkflowWriter.Conflict();
            var text = RegisterText.Normalize(command.Text);
            if (version.OcrText == text) return request.Id;
            if (version.OcrText != null || request.Revision != command.ExpectedRevision || text.Length == 0)
                throw WorkflowWriter.Conflict();
            version.OcrText = text;
            writer.Record(request, "IndexLetter", request.Status, version.FileId.ToString());
            return request.Id;
        }, ct);
    }
}
