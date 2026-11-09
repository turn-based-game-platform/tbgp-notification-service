namespace TurnBasedGame.NotificationService.Api.Hubs;

public enum AdminFeedEventType
{
    MessageSent,
    InviteCreated,
    InviteAccepted,
    InviteDeclined,
    InviteCancelled,
    InviteExpired,
    SystemBroadcastSent,
    GameSessionStarted,
    GameTurnMade,
    GameSessionFinished,
    GameSessionRolledBack,
    UserBanned
}

/// <summary>A line of the admin's live feed: what happened, with the ids a card of it links to.</summary>
public abstract record AdminFeedEntry : Push
{
    public required AdminFeedEventType EventType { get; init; }
}

public sealed record MessageSentFeedEntry : AdminFeedEntry
{
    public required Guid ConversationId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid SenderId { get; init; }
    public required Guid RecipientId { get; init; }
}

public sealed record InviteFeedEntry : AdminFeedEntry
{
    public required Guid InviteId { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid InviterId { get; init; }
    public required Guid InviteeId { get; init; }
}

public sealed record SystemBroadcastFeedEntry : AdminFeedEntry
{
    public required Guid ConversationId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid IssuedByAdminId { get; init; }
}

public sealed record GameSessionStartedFeedEntry : AdminFeedEntry
{
    public required Guid GameSessionId { get; init; }
    public required string GameType { get; init; }
    public required IReadOnlyList<Guid> ParticipantIds { get; init; }
}

public sealed record GameTurnMadeFeedEntry : AdminFeedEntry
{
    public required Guid GameSessionId { get; init; }
    public required int StepNumber { get; init; }
    public required Guid ActedByParticipantId { get; init; }
    public required string Action { get; init; }
}

public sealed record GameSessionFinishedFeedEntry : AdminFeedEntry
{
    public required Guid GameSessionId { get; init; }
    public required string FinalStatus { get; init; }
    public string? Reason { get; init; }
    public required IReadOnlyList<Guid> ParticipantIds { get; init; }
}

public sealed record GameSessionRolledBackFeedEntry : AdminFeedEntry
{
    public required Guid GameSessionId { get; init; }
    public required int StepNumber { get; init; }
}

public sealed record UserBannedFeedEntry : AdminFeedEntry
{
    public required Guid PlayerId { get; init; }
    public required string Reason { get; init; }
    public required Guid BannedByAdminId { get; init; }
}
