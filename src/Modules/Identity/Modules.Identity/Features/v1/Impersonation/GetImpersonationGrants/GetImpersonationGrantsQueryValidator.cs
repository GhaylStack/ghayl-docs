using FluentValidation;
using GhaylDocs.Framework.Core.Localization;
using GhaylDocs.Modules.Identity.Contracts.v1.Impersonation.GetImpersonationGrants;
using Microsoft.Extensions.Localization;

namespace GhaylDocs.Modules.Identity.Features.v1.Impersonation.GetImpersonationGrants;

public sealed class GetImpersonationGrantsQueryValidator : AbstractValidator<GetImpersonationGrantsQuery>
{
    public const int MaxTake = 500;

    public GetImpersonationGrantsQueryValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(q => q.Take)
            .GreaterThan(0)
            .LessThanOrEqualTo(MaxTake)
            .WithMessage(_ => localizer["Validation.ImpersonationTakeRange", MaxTake]);
    }
}
