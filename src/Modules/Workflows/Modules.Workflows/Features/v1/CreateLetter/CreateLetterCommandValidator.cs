using FluentValidation;
using GhaylDocs.Modules.Workflows.Contracts.v1;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class CreateLetterCommandValidator : AbstractValidator<CreateLetterCommand>
{
    public CreateLetterCommandValidator()
    {
        RuleFor(x => x.VersionId).NotEmpty();
        RuleFor(x => x.SubmissionKey).NotEmpty();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(240);
        RuleFor(x => x.Party).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Reference).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Classification).Must(c => c is "General" or "Finance" or "Legal" or "Operations");
        RuleFor(x => x.ResponseRequired).Equal(false).When(x => x.Outgoing || x.ReplyTo.HasValue);
        RuleFor(x => x.Due).NotEmpty();
        RuleFor(x => x.ReplyTo).NotEqual(Guid.Empty);
    }
}
