namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// What the server pushes to a connected client. A method's name is the SignalR client method the frontend subscribes
/// to, so renaming one breaks the frontend.
/// </summary>
public interface INotificationsClient
{
    Task OnMessageReceived(MessageReceivedPush push);

    Task OnInviteReceived(InviteReceivedPush push);

    Task OnInviteStatusChanged(InviteStatusChangedPush push);

    Task OnGameStateChanged(GameStateChangedPush push);

    Task OnSessionStarted(SessionStartedPush push);

    Task OnSessionFinished(SessionFinishedPush push);

    Task OnSystemBroadcast(SystemBroadcastPush push);

    Task OnUserBanned(UserBannedPush push);

    Task OnAdminFeedUpdated(AdminFeedEntry entry);
}
