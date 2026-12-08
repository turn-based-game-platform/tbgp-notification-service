using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteDeclinedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteDeclinedEvent>
{
    public Task Consume(ConsumeContext<InviteDeclinedEvent> context)
    {
        var msg = context.Message;
        return InvitePushes.StatusChangedAsync(hub,
            new InviteIds(msg.EventId, msg.InviteId, msg.ConversationId, msg.InviterId, msg.InviteeId),
            InviteStatus.Declined, AdminFeedEventType.InviteDeclined, context.CancellationToken);
    }
}
