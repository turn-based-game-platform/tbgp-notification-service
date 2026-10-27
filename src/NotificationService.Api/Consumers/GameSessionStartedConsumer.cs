using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionStartedConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<GameSessionStartedEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<GameSessionStartedEvent> context)
    {
        var msg = context.Message;

        // Each participant gets the start together with THEIR OWN view of the starting position (hidden
        // info already stripped by the game processor), so play can begin without a round-trip.
        foreach (var v in msg.Views)
        {
            await hub.Clients.Group($"user:{v.PlayerId}").SendAsync("OnSessionStarted", new
            {
                msg.GameSessionId,
                msg.GameType,
                msg.OriginType,
                msg.FirstTurnParticipantId,
                v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameSessionStarted",
            msg.GameSessionId,
            msg.GameType,
            msg.ParticipantIds
        }, context.CancellationToken);
    }
}
