using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameTurnMadeConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<GameTurnMadeEvent>
{
    public async Task Consume(ConsumeContext<GameTurnMadeEvent> context)
    {
        var msg = context.Message;

        // Each participant gets their own view — the game stripped what they may not see — never another's.
        foreach (var v in msg.Views)
        {
            await hub.Clients.Group(NotificationGroups.User(v.PlayerId)).OnGameStateChanged(new GameStateChangedPush
            {
                EventId = msg.EventId,
                Trigger = GameStateTrigger.TurnMade,
                GameSessionId = msg.GameSessionId,
                GameType = msg.GameType,
                StepNumber = msg.StepNumber,
                ActedByParticipantId = msg.ActedByParticipantId,
                CurrentTurnParticipantId = msg.NextTurnParticipantId,
                View = v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new GameTurnMadeFeedEntry
        {
            EventType = AdminFeedEventType.GameTurnMade,
            EventId = msg.EventId,
            GameSessionId = msg.GameSessionId,
            StepNumber = msg.StepNumber,
            ActedByParticipantId = msg.ActedByParticipantId,
            Action = msg.Action
        }, context.CancellationToken);
    }
}
