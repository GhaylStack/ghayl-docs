using GhaylDocs.Framework.Core.Context;
using GhaylDocs.Framework.Core.Exceptions;
using GhaylDocs.Framework.Web.Realtime;
using GhaylDocs.Modules.Chat.Contracts.v1.Commands;
using GhaylDocs.Modules.Chat.Data;
using GhaylDocs.Modules.Chat.Features.v1.Internal;
using GhaylDocs.Modules.Chat.Localization;
using Mediator;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Chat.Features.v1.Reactions.RemoveReaction;

public sealed class RemoveReactionCommandHandler(
    ChatDbContext db,
    ICurrentUser currentUser,
    IHubContext<AppHub> hub)
    : ICommandHandler<RemoveReactionCommand, Unit>
{
    public async ValueTask<Unit> Handle(RemoveReactionCommand cmd, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cmd);
        var userId = currentUser.GetUserId();
        if (userId == Guid.Empty) throw new UnauthorizedException("no current user").Localized("Error.NoCurrentUser");
        var currentUserId = userId.ToString();

        var message = await db.Messages.FirstOrDefaultAsync(m => m.Id == cmd.MessageId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Message not found.").Localized<ChatResources>("Chat.MessageNotFound");

        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == message.ChannelId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Message not found.").Localized<ChatResources>("Chat.MessageNotFound");
        channel.RequireMember(currentUserId);

        if (!message.RemoveReaction(currentUserId, cmd.Emoji))
        {
            // Already absent — idempotent no-op, no broadcast.
            return Unit.Value;
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await hub.Clients.Group($"channel:{channel.Id}")
            .SendAsync("ChatReactionChanged",
                new { channelId = channel.Id, messageId = message.Id, userId = currentUserId, emoji = cmd.Emoji.Trim(), kind = "removed" },
                cancellationToken)
            .ConfigureAwait(false);
        return Unit.Value;
    }
}
