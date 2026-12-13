using FluentValidation;
using GhaylDocs.Framework.Core.Localization;
using GhaylDocs.Modules.Identity.Contracts.v1.Users.ResendConfirmationEmail;
using Microsoft.Extensions.Localization;

namespace GhaylDocs.Modules.Identity.Features.v1.Users.ResendConfirmationEmail;

public sealed class ResendConfirmationEmailCommandValidator : AbstractValidator<ResendConfirmationEmailCommand>
{
    public ResendConfirmationEmailCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(_ => localizer["Validation.UserIdRequired"]);
    }
}
