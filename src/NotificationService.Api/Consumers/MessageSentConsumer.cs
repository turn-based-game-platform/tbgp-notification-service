using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class MessageSentConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<MessageSentEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<MessageSentEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group($"user:{msg.RecipientId}").SendAsync("OnMessageReceived", new
        {
            msg.ConversationId,
            msg.MessageId,
            msg.SenderId,
            msg.BodyPreview,
            msg.SentAtUtc
        }, context.CancellationToken);

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "MessageSent",
            msg.ConversationId,
            msg.MessageId,
            msg.SenderId,
            msg.RecipientId
        }, context.CancellationToken);
    }
}
