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

        await InvitePushes.FeedAsync(hub,
            new InviteIds(msg.EventId, msg.InviteId, msg.ConversationId, msg.InviterId, msg.InviteeId),
            AdminFeedEventType.InviteCreated, context.CancellationToken);
    }
}
