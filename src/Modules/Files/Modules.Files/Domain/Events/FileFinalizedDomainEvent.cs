using GhaylDocs.Framework.Core.Domain;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;

namespace GhaylDocs.Modules.Files.Domain.Events;

public sealed record FileFinalizedDomainEvent(
    Guid FileAssetId,
    string OwnerType,
    Guid? OwnerId,
    FileAssetStatus FinalStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
