using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteDeclinedConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<InviteDeclinedEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<InviteDeclinedEvent> context)
    {
        var msg = context.Message;
        var payload = new
        {
            msg.InviteId,
            msg.ConversationId,
            Status = "Declined"
        };

        await hub.Clients.Group($"user:{msg.InviterId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group($"user:{msg.InviteeId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteDeclined",
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
