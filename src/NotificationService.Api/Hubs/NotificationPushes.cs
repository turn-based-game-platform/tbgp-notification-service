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
    public required string BodyPreview { get; init; }
    public required DateTime SentAtUtc { get; init; }
}

public sealed record InviteReceivedPush : Push
{
    public required Guid InviteId { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid InviterId { get; init; }
    public required DateTime ExpiresAtUtc { get; init; }
}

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
    public required string GameType { get; init; }
    public required int StepNumber { get; init; }

    /// <summary>Who made the turn; null for a rollback.</summary>
    public Guid? ActedByParticipantId { get; init; }

    public required Guid CurrentTurnParticipantId { get; init; }
    public required JsonElement View { get; init; }
}

public sealed record SessionStartedPush : Push
{
    public required Guid GameSessionId { get; init; }
    public required string GameType { get; init; }
    public required string OriginType { get; init; }
    public required Guid FirstTurnParticipantId { get; init; }
    public required JsonElement View { get; init; }
}

public sealed record SessionFinishedPush : Push
{
    public required Guid GameSessionId { get; init; }
    public required string FinalStatus { get; init; }
    public string? Reason { get; init; }
    public required IReadOnlyList<GameParticipantResult> Results { get; init; }
}

public sealed record SystemBroadcastPush : Push
{
    public required Guid ConversationId { get; init; }
    public required Guid MessageId { get; init; }
    public required string BodyPreview { get; init; }
}

public sealed record UserBannedPush : Push
{
    public required Guid PlayerId { get; init; }
    public required string Reason { get; init; }
}
