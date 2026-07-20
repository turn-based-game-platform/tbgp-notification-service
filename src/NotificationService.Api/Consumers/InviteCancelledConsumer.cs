using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteCancelledConsumer(IHubContext<NotificationsHub> hub) : IConsumer<InviteCancelledEvent>
{
    public async Task Consume(ConsumeContext<InviteCancelledEvent> context)
    {
        var msg = context.Message;
        var payload = new
        {
            msg.InviteId,
            msg.ConversationId,
            Status = "Cancelled"
        };

        await hub.Clients.Group($"user:{msg.InviterId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group($"user:{msg.InviteeId}").SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteCancelled",
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}