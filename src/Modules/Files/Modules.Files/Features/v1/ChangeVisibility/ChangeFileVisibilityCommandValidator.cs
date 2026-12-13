using FluentValidation;
using GhaylDocs.Modules.Files.Contracts.v1.Commands;
using GhaylDocs.Modules.Files.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylDocs.Modules.Files.Features.v1.ChangeVisibility;

public sealed class ChangeFileVisibilityCommandValidator : AbstractValidator<ChangeFileVisibilityCommand>
{
    public ChangeFileVisibilityCommandValidator(IStringLocalizer<FilesResources> localizer)
    {
        RuleFor(x => x.FileAssetId).NotEmpty();

        RuleFor(x => x.Visibility)
            .IsInEnum()
            .WithMessage(_ => localizer["Files.VisibilityInvalid"]);
    }
}
