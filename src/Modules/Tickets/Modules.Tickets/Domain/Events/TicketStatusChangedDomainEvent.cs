using GhaylDocs.Framework.Core.Domain;
using GhaylDocs.Modules.Tickets.Contracts.Dtos;

namespace GhaylDocs.Modules.Tickets.Domain.Events;

public sealed record TicketStatusChangedDomainEvent(
    Guid TicketId,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
