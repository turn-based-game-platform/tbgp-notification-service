using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionStartedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<GameSessionStartedEvent>
{
    public async Task Consume(ConsumeContext<GameSessionStartedEvent> context)
    {
        var msg = context.Message;

        // The start comes with each participant's own view of the starting position, so play begins without a request.
        foreach (var v in msg.Views)
        {
            await hub.Clients.Group(NotificationGroups.User(v.PlayerId)).OnSessionStarted(new SessionStartedPush
            {
                EventId = msg.EventId,
                GameSessionId = msg.GameSessionId,
                GameType = msg.GameType,
                OriginType = msg.OriginType,
                FirstTurnParticipantId = msg.FirstTurnParticipantId,
                View = v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new GameSessionStartedFeedEntry
        {
            EventType = AdminFeedEventType.GameSessionStarted,
            EventId = msg.EventId,
            GameSessionId = msg.GameSessionId,
            GameType = msg.GameType,
            ParticipantIds = msg.ParticipantIds
        }, context.CancellationToken);
    }
}
