using System.Text.Json;
using TurnBasedGame.Contracts.GameService;

namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// What every push carries. A push is not part of the transaction, so it may rarely arrive twice, and a client drops
/// a repeat by the id of its event.
/// </summary>
public abstract record Push
{
    public required Guid EventId { get; init; }
}

public sealed record MessageReceivedPush : Push
{
    public required Guid ConversationId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid SenderId { get; init; }

    /// <summary>
    /// The message's start: at most 120 UTF-16 units, cut between whole characters (graphemes); the whole text is read
    /// from the conversation.
    /// </summary>
    public required string BodyPreview { get; init; }

    public required DateTime SentAtUtc { get; init; }
}

public sealed record InviteReceivedPush : Push
{
    public required Guid InviteId { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid InviterId { get; init; }

    /// <summary>Past it the invite cannot be accepted; its expiry is pushed when something touches it, not at this moment.</summary>
    public required DateTime ExpiresAtUtc { get; init; }
}

/// <summary>An invite's status once it is no longer pending.</summary>
public enum InviteStatus
{
    Accepted,
    Declined,
    Cancelled,
    Expired
}

public sealed record InviteStatusChangedPush : Push
{
    public required Guid InviteId { get; init; }
    public required Guid ConversationId { get; init; }
    public required InviteStatus Status { get; init; }
}

/// <summary>What changed a game's state: a player's turn, or an admin's rollback.</summary>
public enum GameStateTrigger
{
    TurnMade,
    RolledBack
}

/// <summary>
/// A state change a client handles by replacing its view: <see cref="View"/> is the receiving player's own, with
/// hidden information already stripped by the game processor.
/// </summary>
public sealed record GameStateChangedPush : Push
{
    public required GameStateTrigger Trigger { get; init; }
    public required Guid GameSessionId { get; init; }

    /// <summary>The game's key (<c>tictactoe</c>, <c>battleship</c>, …): the client reads the view by its contract.</summary>
    public required string GameType { get; init; }

    /// <summary>The step the game stands at after the change: the turn's number, or the step a rollback went back to.</summary>
    public required int StepNumber { get; init; }

    /// <summary>Who made the turn; null for a rollback.</summary>
    public Guid? ActedByParticipantId { get; init; }

    /// <summary>Whose turn it is now; a game may give the same player the next turn.</summary>
    public required Guid CurrentTurnParticipantId { get; init; }

    public required JsonElement View { get; init; }
}

public sealed record SessionStartedPush : Push
{
    public required Guid GameSessionId { get; init; }

    /// <summary>The game's key (<c>tictactoe</c>, <c>battleship</c>, …): the client reads the view by its contract.</summary>
    public required string GameType { get; init; }

    /// <summary>What created the game: <c>Invite</c>.</summary>
    public required string OriginType { get; init; }

    public required Guid FirstTurnParticipantId { get; init; }

    /// <summary>The receiving player's own view of the starting position, hidden information stripped.</summary>
    public required JsonElement View { get; init; }
}

public sealed record SessionFinishedPush : Push
{
    public required Guid GameSessionId { get; init; }

    /// <summary>How the game ended: <c>Decided</c>, <c>Draw</c> or <c>Aborted</c>.</summary>
    public required string FinalStatus { get; init; }

    /// <summary>The game's or the platform's code of the ending (<c>AllShipsSunk</c>, <c>AdminForceFinish</c>); null when there is none.</summary>
    public string? Reason { get; init; }

    /// <summary>Each participant's standing, rank and score; empty for a game aborted with no result.</summary>
    public required IReadOnlyList<GameParticipantResult> Results { get; init; }
}

public sealed record SystemBroadcastPush : Push
{
    public required Guid ConversationId { get; init; }
    public required Guid MessageId { get; init; }

    /// <summary>The message's start: at most 120 UTF-16 units, cut between whole characters (graphemes).</summary>
    public required string BodyPreview { get; init; }
}

public sealed record UserBannedPush : Push
{
    public required Guid PlayerId { get; init; }

    /// <summary>The admin's reason, as written.</summary>
    public required string Reason { get; init; }
}
