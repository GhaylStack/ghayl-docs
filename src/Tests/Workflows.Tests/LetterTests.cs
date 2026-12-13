using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;
using Shouldly;
using Xunit;

namespace Workflows.Tests;

public sealed class LetterTests
{
    [Fact]
    public void Register_year_changes_at_utc_midnight_independently_of_display_offset()
    {
        var midnight = new DateTimeOffset(2032, 1, 1, 4, 0, 0, TimeSpan.FromHours(4));
        RegisterText.Year(midnight.AddTicks(-1)).ShouldBe(2031);
        RegisterText.Year(midnight).ShouldBe(2032);
    }

    [Theory]
    [InlineData(" خِطاب رقم ١٢ ", "خطاب رقم 12")]
    [InlineData("ab-۰۰۱", "AB-001")]
    [InlineData("IN-2026-000123", "IN-2026-000123")]
    public void Search_preserves_leading_zeroes_and_normalizes_mixed_text(string input, string expected)
        => RegisterText.Normalize(input).ShouldBe(expected);

    [Fact]
    public void Tracking_requires_revision_recipient_and_closure_reason()
    {
        var validator = new TrackLetterCommandValidator();
        var command = new TrackLetterCommand(Guid.NewGuid(), 1, "Refer");
        validator.Validate(command).IsValid.ShouldBeFalse();
        validator.Validate(command with { Recipient = Guid.NewGuid() }).IsValid.ShouldBeTrue();
        validator.Validate(command with { Action = "Close", Reason = " " }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Action = "Acknowledge", ExpectedRevision = 0 }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Action = "Delete" }).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Validate_required_identity_and_product_fields()
    {
        var validator = new CreateLetterCommandValidator();
        var command = new CreateLetterCommand(Guid.NewGuid(), Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { Due = default }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Classification = "Unknown" }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Outgoing = true, ResponseRequired = true }).IsValid.ShouldBeFalse();
        validator.Validate(command with { VersionId = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Subject = " " }).IsValid.ShouldBeFalse();
        validator.Validate(command with { SubmissionKey = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Party = " " }).IsValid.ShouldBeFalse();
    }
}
