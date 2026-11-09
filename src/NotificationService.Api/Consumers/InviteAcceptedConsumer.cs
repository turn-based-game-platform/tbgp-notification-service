using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteAcceptedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteAcceptedEvent>
{
    public async Task Consume(ConsumeContext<InviteAcceptedEvent> context)
    {
        var msg = context.Message;
        var push = new InviteStatusChangedPush
        {
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            Status = InviteStatus.Accepted
        };

        await hub.Clients.Group(NotificationGroups.User(msg.InviterId)).OnInviteStatusChanged(push, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).OnInviteStatusChanged(push, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new InviteFeedEntry
        {
            EventType = AdminFeedEventType.InviteAccepted,
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            InviterId = msg.InviterId,
            InviteeId = msg.InviteeId
        }, context.CancellationToken);
    }
}
