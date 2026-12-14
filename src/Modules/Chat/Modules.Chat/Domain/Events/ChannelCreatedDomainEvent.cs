using GhaylDocs.Framework.Core.Domain;
using GhaylDocs.Modules.Chat.Contracts.v1.DTOs;

namespace GhaylDocs.Modules.Chat.Domain.Events;

public sealed record ChannelCreatedDomainEvent(
    Guid ChannelId,
    ChannelType Type,
    string? Name,
    string CreatedByUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
