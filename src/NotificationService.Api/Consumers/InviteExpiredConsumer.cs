using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteExpiredConsumer(IHubContext<NotificationsHub> hub) : IConsumer<InviteExpiredEvent>
{
    public async Task Consume(ConsumeContext<InviteExpiredEvent> context)
    {
        var msg = context.Message;
        var payload = new
        {
            msg.EventId,
            msg.InviteId,
            msg.ConversationId,
            Status = "Expired"
        };

        await hub.Clients.Group(NotificationGroups.User(msg.InviterId)).SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).SendAsync("OnInviteStatusChanged", payload, context.CancellationToken);
        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteExpired",
            msg.EventId,
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
