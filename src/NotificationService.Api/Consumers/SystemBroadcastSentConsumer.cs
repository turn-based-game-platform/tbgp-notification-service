using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class SystemBroadcastSentConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<SystemBroadcastSentEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<SystemBroadcastSentEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group($"user:{msg.ConversationId}").SendAsync("OnSystemBroadcast", new
        {
            msg.ConversationId,
            msg.MessageId,
            msg.BodyPreview
        }, context.CancellationToken);

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "SystemBroadcastSent",
            msg.ConversationId,
            msg.MessageId,
            msg.IssuedByAdminId
        }, context.CancellationToken);
    }
}
