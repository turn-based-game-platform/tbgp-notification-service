using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteCancelledConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteCancelledEvent>
{
    public Task Consume(ConsumeContext<InviteCancelledEvent> context)
    {
        var msg = context.Message;
        return InvitePushes.StatusChangedAsync(hub,
            new InviteIds(msg.EventId, msg.InviteId, msg.ConversationId, msg.InviterId, msg.InviteeId),
            InviteStatus.Cancelled, AdminFeedEventType.InviteCancelled, context.CancellationToken);
    }
}
