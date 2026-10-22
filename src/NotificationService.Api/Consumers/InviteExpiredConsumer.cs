using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteExpiredConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<InviteExpiredEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<InviteExpiredEvent> context)
    {
        var msg = context.Message;
        var payload = new
        {
            msg.InviteId,
            msg.ConversationId,
            Status = "Expired"
        };

        await hub.Clients.Group($"user:{msg.InviterId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group($"user:{msg.InviteeId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteExpired",
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
