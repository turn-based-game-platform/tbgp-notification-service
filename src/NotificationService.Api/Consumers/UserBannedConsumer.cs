using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class UserBannedConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<UserBannedEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<UserBannedEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group($"user:{msg.PlayerId}").SendAsync("OnUserBanned", new
        {
            msg.PlayerId,
            msg.Reason
        }, context.CancellationToken);

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "UserBanned",
            msg.PlayerId,
            msg.Reason,
            msg.BannedByAdminId
        }, context.CancellationToken);
    }
}
