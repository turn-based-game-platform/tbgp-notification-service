using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.GameService;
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
                msg.GameSessionId,
                msg.FinalStatus
            }, context.CancellationToken);
        }

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameSessionFinished",
            msg.GameSessionId,
            msg.FinalStatus,
            msg.ParticipantIds
        }, context.CancellationToken);
    }
}