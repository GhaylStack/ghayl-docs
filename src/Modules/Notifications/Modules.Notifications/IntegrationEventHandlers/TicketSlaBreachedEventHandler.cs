using GhaylDocs.Modules.Identity.Contracts.Services;
using GhaylDocs.Framework.Eventing.Abstractions;
using GhaylDocs.Framework.Web.Realtime;
using GhaylDocs.Modules.Notifications.Data;
using GhaylDocs.Modules.Notifications.Domain;
using GhaylDocs.Modules.Tickets.Contracts.Events;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Notifications.IntegrationEventHandlers;

public sealed class TicketSlaBreachedEventHandler(NotificationsDbContext db, IHubContext<AppHub> hub, IMobileNotificationDelivery? push = null)
    : IIntegrationEventHandler<TicketSlaBreachedEvent>
{
    public async Task HandleAsync(TicketSlaBreachedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var item = Notification.Create(@event.RecipientId.ToString(), "ticket.sla", "Ticket service deadline exceeded",
            @event.Target, $"/tickets/{@event.TicketId}", @event.Source,
            new { @event.TicketId, @event.Target, @event.DueAtUtc }, @event.Id);
        await NotificationDelivery.DeliverAsync(db, hub, @event.TenantId, item, ct, push).ConfigureAwait(false);
    }
}
