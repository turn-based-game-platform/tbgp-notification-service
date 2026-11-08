using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class UserBannedConsumer(IHubContext<NotificationsHub> hub) : IConsumer<UserBannedEvent>
{
    public async Task Consume(ConsumeContext<UserBannedEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group(NotificationGroups.User(msg.PlayerId)).SendAsync("OnUserBanned", new
        {
            msg.EventId,
            msg.PlayerId,
            msg.Reason
        }, context.CancellationToken);

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "UserBanned",
            msg.EventId,
            msg.PlayerId,
            msg.Reason,
            msg.BannedByAdminId
        }, context.CancellationToken);
    }
}
