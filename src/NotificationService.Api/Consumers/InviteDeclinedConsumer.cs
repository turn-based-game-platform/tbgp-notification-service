using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteDeclinedConsumer(IHubContext<NotificationsHub> hub) : IConsumer<InviteDeclinedEvent>
{
    public async Task Consume(ConsumeContext<InviteDeclinedEvent> context)
    {
        var msg = context.Message;
        var payload = new
        {
            msg.EventId,
            msg.InviteId,
            msg.ConversationId,
            Status = "Declined"
        };

        await hub.Clients.Group(NotificationGroups.User(msg.InviterId)).SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteDeclined",
            msg.EventId,
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
