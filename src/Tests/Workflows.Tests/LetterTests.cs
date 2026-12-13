using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;
using Shouldly;
using Xunit;

namespace Workflows.Tests;

public sealed class LetterTests
{
    [Fact]
    public void Validate_required_identity_and_product_fields()
    {
        var validator = new CreateLetterCommandValidator();
        var command = new CreateLetterCommand(Guid.NewGuid(), Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { VersionId = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Subject = " " }).IsValid.ShouldBeFalse();
        validator.Validate(command with { SubmissionKey = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Party = " " }).IsValid.ShouldBeFalse();
    }
}
