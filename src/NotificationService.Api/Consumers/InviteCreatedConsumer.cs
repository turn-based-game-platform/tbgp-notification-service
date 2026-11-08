using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteCreatedConsumer(IHubContext<NotificationsHub> hub) : IConsumer<InviteCreatedEvent>
{
    public async Task Consume(ConsumeContext<InviteCreatedEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group(NotificationGroups.User(msg.InviteeId)).SendAsync("OnInviteReceived", new
        {
            msg.EventId,
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.ExpiresAtUtc
        }, context.CancellationToken);

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "InviteCreated",
            msg.EventId,
            msg.InviteId,
            msg.ConversationId,
            msg.InviterId,
            msg.InviteeId
        }, context.CancellationToken);
    }
}
