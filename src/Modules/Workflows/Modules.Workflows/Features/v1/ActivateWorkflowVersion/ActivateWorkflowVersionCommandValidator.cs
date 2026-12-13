using FluentValidation;
using GhaylDocs.Modules.Workflows.Contracts.v1;

namespace GhaylDocs.Modules.Workflows.Features.v1.ActivateWorkflowVersion;

public sealed class ActivateWorkflowVersionCommandValidator : AbstractValidator<ActivateWorkflowVersionCommand>
{
    public ActivateWorkflowVersionCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
