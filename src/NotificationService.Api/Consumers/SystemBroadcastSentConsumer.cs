using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class SystemBroadcastSentConsumer(IHubContext<NotificationsHub> hub) : IConsumer<SystemBroadcastSentEvent>
{
    public async Task Consume(ConsumeContext<SystemBroadcastSentEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group($"user:{msg.ConversationId}").SendAsync("OnSystemBroadcast", new
        {
            msg.EventId,
            msg.ConversationId,
            msg.MessageId,
            msg.BodyPreview
        }, context.CancellationToken);

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "SystemBroadcastSent",
            msg.EventId,
            msg.ConversationId,
            msg.MessageId,
            msg.IssuedByAdminId
        }, context.CancellationToken);
    }
}
