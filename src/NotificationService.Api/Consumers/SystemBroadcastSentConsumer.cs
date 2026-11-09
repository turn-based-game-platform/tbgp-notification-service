using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class SystemBroadcastSentConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<SystemBroadcastSentEvent>
{
    public async Task Consume(ConsumeContext<SystemBroadcastSentEvent> context)
    {
        var msg = context.Message;

        // The event does not name the participants yet, so nobody is in this group: players see the message when
        // they next load the chat.
        await hub.Clients.Group(NotificationGroups.User(msg.ConversationId)).OnSystemBroadcast(new SystemBroadcastPush
        {
            EventId = msg.EventId,
            ConversationId = msg.ConversationId,
            MessageId = msg.MessageId,
            BodyPreview = msg.BodyPreview
        }, context.CancellationToken);

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new SystemBroadcastFeedEntry
        {
            EventType = AdminFeedEventType.SystemBroadcastSent,
            EventId = msg.EventId,
            ConversationId = msg.ConversationId,
            MessageId = msg.MessageId,
            IssuedByAdminId = msg.IssuedByAdminId
        }, context.CancellationToken);
    }
}
