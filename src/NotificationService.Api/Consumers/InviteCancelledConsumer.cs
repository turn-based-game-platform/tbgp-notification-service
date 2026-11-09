using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteCancelledConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteCancelledEvent>
{
    public async Task Consume(ConsumeContext<InviteCancelledEvent> context)
    {
        var msg = context.Message;
        var push = new InviteStatusChangedPush
        {
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            Status = InviteStatus.Cancelled
        };

        await hub.Clients.Group(NotificationGroups.User(msg.InviterId)).OnInviteStatusChanged(push, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).OnInviteStatusChanged(push, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new InviteFeedEntry
        {
            EventType = AdminFeedEventType.InviteCancelled,
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            InviterId = msg.InviterId,
            InviteeId = msg.InviteeId
        }, context.CancellationToken);
    }
}
