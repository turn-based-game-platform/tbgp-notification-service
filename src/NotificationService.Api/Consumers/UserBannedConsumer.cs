using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

/// <summary>
/// A ban on the admins' feed. The banned player is told on each of their own connections, which then close, by
/// <see cref="AccountAccessEndedConsumer"/> — on the instance that holds them.
/// </summary>
public sealed class UserBannedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<UserBannedEvent>
{
    public async Task Consume(ConsumeContext<UserBannedEvent> context)
    {
        var msg = context.Message;

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new UserBannedFeedEntry
        {
            EventType = AdminFeedEventType.UserBanned,
            EventId = msg.EventId,
            PlayerId = msg.PlayerId,
            Reason = msg.Reason,
            BannedByAdminId = msg.BannedByAdminId
        }, context.CancellationToken);
    }
}
