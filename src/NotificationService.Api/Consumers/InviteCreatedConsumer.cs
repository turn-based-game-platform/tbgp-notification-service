using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteCreatedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteCreatedEvent>
{
    public async Task Consume(ConsumeContext<InviteCreatedEvent> context)
    {
        var msg = context.Message;

        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).OnInviteReceived(new InviteReceivedPush
        {
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            InviterId = msg.InviterId,
            ExpiresAtUtc = msg.ExpiresAtUtc
        }, context.CancellationToken);

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new InviteFeedEntry
        {
            EventType = AdminFeedEventType.InviteCreated,
            EventId = msg.EventId,
            InviteId = msg.InviteId,
            ConversationId = msg.ConversationId,
            InviterId = msg.InviterId,
            InviteeId = msg.InviteeId
        }, context.CancellationToken);
    }
}
