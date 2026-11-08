namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// What the server pushes to a connected client. A method's name is the SignalR client method the frontend subscribes
/// to, so renaming one breaks the frontend. The token, last in each, is not sent: SignalR takes it for the write, which
/// may wait on a client that reads slowly.
/// </summary>
public interface INotificationsClient
{
    Task OnMessageReceived(MessageReceivedPush push, CancellationToken cancellationToken);

    Task OnInviteReceived(InviteReceivedPush push, CancellationToken cancellationToken);

    Task OnInviteStatusChanged(InviteStatusChangedPush push, CancellationToken cancellationToken);

    Task OnGameStateChanged(GameStateChangedPush push, CancellationToken cancellationToken);

    Task OnSessionStarted(SessionStartedPush push, CancellationToken cancellationToken);

    Task OnSessionFinished(SessionFinishedPush push, CancellationToken cancellationToken);

    Task OnSystemBroadcast(SystemBroadcastPush push, CancellationToken cancellationToken);

    Task OnUserBanned(UserBannedPush push, CancellationToken cancellationToken);

    Task OnAdminFeedUpdated(AdminFeedEntry entry, CancellationToken cancellationToken);
}
