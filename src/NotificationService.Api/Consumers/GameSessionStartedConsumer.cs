using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionStartedConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<GameSessionStartedEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<GameSessionStartedEvent> context)
    {
        var msg = context.Message;
        foreach (var participantId in msg.ParticipantIds)
        {
            await hub.Clients.Group($"user:{participantId}").SendAsync("OnSessionStarted", new
            {
                msg.GameSessionId,
                msg.OriginType,
                msg.FirstTurnParticipantId
            }, context.CancellationToken);
        }

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameSessionStarted",
            msg.GameSessionId,
            msg.ParticipantIds
        }, context.CancellationToken);
    }
}
