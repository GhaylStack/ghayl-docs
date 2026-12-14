using FluentValidation;
using GhaylDocs.Modules.Multitenancy.Contracts.v1.ChangeTenantActivation;

namespace GhaylDocs.Modules.Multitenancy.Features.v1.ChangeTenantActivation;

internal sealed class ChangeTenantActivationCommandValidator : AbstractValidator<ChangeTenantActivationCommand>
{
    public ChangeTenantActivationCommandValidator() =>
       RuleFor(t => t.TenantId)
           .NotEmpty();
}