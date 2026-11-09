using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionFinishedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<GameSessionFinishedEvent>
{
    public async Task Consume(ConsumeContext<GameSessionFinishedEvent> context)
    {
        var msg = context.Message;

        foreach (var participantId in msg.ParticipantIds)
        {
            await hub.Clients.Group(NotificationGroups.User(participantId)).OnSessionFinished(new SessionFinishedPush
            {
                EventId = msg.EventId,
                GameSessionId = msg.GameSessionId,
                FinalStatus = msg.FinalStatus,
                Reason = msg.Reason,
                Results = msg.Results
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new GameSessionFinishedFeedEntry
        {
            EventType = AdminFeedEventType.GameSessionFinished,
            EventId = msg.EventId,
            GameSessionId = msg.GameSessionId,
            FinalStatus = msg.FinalStatus,
            Reason = msg.Reason,
            ParticipantIds = msg.ParticipantIds
        }, context.CancellationToken);
    }
}
