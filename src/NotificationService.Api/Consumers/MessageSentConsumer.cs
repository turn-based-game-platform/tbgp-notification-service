using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class MessageSentConsumer(IHubContext<NotificationsHub> hub) : IConsumer<MessageSentEvent>
{
    public async Task Consume(ConsumeContext<MessageSentEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group(NotificationGroups.User(msg.RecipientId)).SendAsync("OnMessageReceived", new
        {
            msg.EventId,
            msg.ConversationId,
            msg.MessageId,
            msg.SenderId,
            msg.BodyPreview,
            msg.SentAtUtc
        }, context.CancellationToken);

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "MessageSent",
            msg.EventId,
            msg.ConversationId,
            msg.MessageId,
            msg.SenderId,
            msg.RecipientId
        }, context.CancellationToken);
    }
}
