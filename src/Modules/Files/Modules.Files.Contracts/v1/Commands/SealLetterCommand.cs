using Mediator;

namespace GhaylDocs.Modules.Files.Contracts.v1.Commands;

public sealed record SealLetterCommand(Guid FileId, Guid RequestId) : ICommand<string>;
