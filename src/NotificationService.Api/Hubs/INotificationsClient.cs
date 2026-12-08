namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// What the server pushes to a connected client. A method's name is the SignalR client method the frontend subscribes
/// to, so renaming one breaks the frontend. The token, last in each, is not sent: SignalR takes it for the write, which
/// may wait on a client that reads slowly.
/// </summary>
public interface INotificationsClient
{
    /// <summary>A new message, to its recipient; the sender is not told.</summary>
    Task OnMessageReceived(MessageReceivedPush push, CancellationToken cancellationToken);

    /// <summary>An invite to a game, to the player invited.</summary>
    Task OnInviteReceived(InviteReceivedPush push, CancellationToken cancellationToken);

    /// <summary>An invite accepted, declined, cancelled or expired, to both its players.</summary>
    Task OnInviteStatusChanged(InviteStatusChangedPush push, CancellationToken cancellationToken);

    /// <summary>A turn made or a rollback, to each participant with their own view of the game after it.</summary>
    Task OnGameStateChanged(GameStateChangedPush push, CancellationToken cancellationToken);

    /// <summary>
    /// A game started — when it was created, or once the last player's setup was in — to each participant with their own
    /// view of the starting position.
    /// </summary>
    Task OnSessionStarted(SessionStartedPush push, CancellationToken cancellationToken);

    /// <summary>A game finished, to each participant, with every participant's result.</summary>
    Task OnSessionFinished(SessionFinishedPush push, CancellationToken cancellationToken);

    /// <summary>
    /// An admin's message in a conversation, meant for its participants — not delivered live yet: the event does not name
    /// them, so they see it when they next load the conversation.
    /// </summary>
    Task OnSystemBroadcast(SystemBroadcastPush push, CancellationToken cancellationToken);

    /// <summary>The player's ban, on each of their connections, which then close.</summary>
    Task OnUserBanned(UserBannedPush push, CancellationToken cancellationToken);

    /// <summary>An entry of the admins' live feed — any of the events above — to the connections holding the admin scope.</summary>
    Task OnAdminFeedUpdated(AdminFeedEntry entry, CancellationToken cancellationToken);
}
