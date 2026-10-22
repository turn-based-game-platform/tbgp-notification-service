using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteCreatedConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<InviteCreatedEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<InviteCreatedEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group($"user:{msg.InviteeId}").SendAsync("OnInviteReceived", new
        {
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.ExpiresAtUtc
        }, context.CancellationToken);

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteCreated",
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
