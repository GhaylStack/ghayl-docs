using Mediator;

namespace GhaylDocs.Modules.Workflows.Contracts.v1;

public sealed record CreateLetterCommand(Guid VersionId, Guid SubmissionKey, string Subject,
    string Party, string Reference, DateOnly Due, Guid? ReplyTo) : ICommand<Guid>;
public sealed record LetterDto(Guid Id, WorkflowRequestDto Request,
    string Party, string Reference, DateOnly Due, Guid? ReplyTo);
public sealed record ListLettersQuery(Guid? RequestId) : IQuery<IReadOnlyList<LetterDto>>;
