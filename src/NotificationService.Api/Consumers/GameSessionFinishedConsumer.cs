using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionFinishedConsumer(IHubContext<NotificationsHub> hub) : IConsumer<GameSessionFinishedEvent>
{
    public async Task Consume(ConsumeContext<GameSessionFinishedEvent> context)
    {
        var msg = context.Message;
        foreach (var participantId in msg.ParticipantIds)
        {
            await hub.Clients.Group($"user:{participantId}").SendAsync("OnSessionFinished", new
            {
                msg.EventId,
                msg.GameSessionId,
                msg.FinalStatus,
                msg.Reason,
                msg.Results
            }, context.CancellationToken);
        }

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameSessionFinished",
            msg.EventId,
            msg.GameSessionId,
            msg.FinalStatus,
            msg.Reason,
            msg.ParticipantIds
        }, context.CancellationToken);
    }
}
