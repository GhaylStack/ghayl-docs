using Mediator;

namespace GhaylDocs.Modules.Workflows.Contracts.v1;

public sealed record CreateLetterCommand(Guid VersionId, Guid SubmissionKey, string Subject,
    string Party, string Reference, DateOnly Due, Guid? ReplyTo, string Classification = "General",
    bool Outgoing = false, bool ResponseRequired = false) : ICommand<Guid>;
public sealed record LetterDto(Guid Id, WorkflowRequestDto Request,
    string Party, string Reference, DateOnly Due, Guid? ReplyTo, string Number, string Classification,
    bool Outgoing, bool ResponseRequired, Guid? ReferredTo, bool Acknowledged, bool Closed,
    IReadOnlyList<LetterVersionDto> Versions, string? ParentNumber, DateOnly? ParentDue);
public sealed record LetterVersionDto(Guid FileId, int Version, string Digest, bool Indexed);
public sealed record IndexLetterCommand(Guid Id, Guid FileId, int ExpectedRevision, string Digest, string Text) : ICommand<Guid>;
public sealed record TrackLetterCommand(Guid Id, int ExpectedRevision, string Action,
    Guid? Recipient = null, string? Reason = null) : ICommand<Guid>;
public sealed record ListLettersQuery(Guid? RequestId, string? Search = null, Guid? UnitId = null,
    bool? Outgoing = null, DateOnly? OverdueBefore = null) : IQuery<IReadOnlyList<LetterDto>>;
