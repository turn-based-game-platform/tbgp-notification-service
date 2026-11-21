using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class MessageSentConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<MessageSentEvent>
{
    public async Task Consume(ConsumeContext<MessageSentEvent> context)
    {
        var msg = context.Message;

        await hub.Clients.Group(NotificationGroups.User(msg.RecipientId)).OnMessageReceived(new MessageReceivedPush
        {
            EventId = msg.EventId,
            ConversationId = msg.ConversationId,
            MessageId = msg.MessageId,
            SenderId = msg.SenderId,
            BodyPreview = msg.BodyPreview,
            SentAtUtc = msg.SentAtUtc
        }, context.CancellationToken);

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new MessageSentFeedEntry
        {
            EventType = AdminFeedEventType.MessageSent,
            EventId = msg.EventId,
            ConversationId = msg.ConversationId,
            MessageId = msg.MessageId,
            SenderId = msg.SenderId,
            RecipientId = msg.RecipientId
        }, context.CancellationToken);
    }
}
