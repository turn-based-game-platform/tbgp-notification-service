using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteAcceptedConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<InviteAcceptedEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<InviteAcceptedEvent> context)
    {
        var msg = context.Message;
        var payload = new
        {
            msg.InviteId,
            msg.ConversationId,
            Status = "Accepted"
        };

        await hub.Clients.Group($"user:{msg.InviterId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group($"user:{msg.InviteeId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteAccepted",
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
