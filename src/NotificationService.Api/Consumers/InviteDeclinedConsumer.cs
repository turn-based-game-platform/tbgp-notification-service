using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteDeclinedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteDeclinedEvent>
{
    public async Task Consume(ConsumeContext<InviteDeclinedEvent> context)
    {
        var msg = context.Message;
        var push = new InviteStatusChangedPush
        {
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            Status = InviteStatus.Declined
        };

        await hub.Clients.Group(NotificationGroups.User(msg.InviterId)).OnInviteStatusChanged(push, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).OnInviteStatusChanged(push, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new InviteFeedEntry
        {
            EventType = AdminFeedEventType.InviteDeclined,
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            InviterId = msg.InviterId,
            InviteeId = msg.InviteeId
        }, context.CancellationToken);
    }
}
