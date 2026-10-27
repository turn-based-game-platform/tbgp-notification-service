# tbgp-notification-service — AI Agent Instructions

## Project Type
.NET 10 microservice — SignalR hub + RabbitMQ consumers. No business domain; a utility PostgreSQL database for delivery deduplication only.

## Domain Responsibility
Sole holder of SignalR WebSocket connections to frontend clients. Subscribes to all RabbitMQ integration events and pushes events to the appropriate user/group via SignalR. No business logic — pure event-to-push mapping.

## Technology Stack
- **Runtime:** .NET 10, C# 14
- **Real-time:** ASP.NET Core SignalR
- **Messaging:** MassTransit 8.3, RabbitMQ (consumer only, no producer)
- **Persistence:** EF Core 10 + Npgsql (PostgreSQL) — `processed_events` table for EventId deduplication only
- **Logging:** Serilog (structured, English-only messages)
- **Testing:** NUnit 4, FluentAssertions 7, MassTransit TestHarness, Testcontainers (PostgreSQL)

## Forbidden Patterns
- **Controllers** — Minimal APIs only
- **Business logic** — this service does not own any domain; it only relays events
- **RabbitMQ producing** — this service only consumes
- **try/catch in endpoints** — centralized `IExceptionHandler` via `Platform.Shared.Web`

## Architectural Rules
- **Single project:** no Domain/Application/Infrastructure layers — just Api with Hub + Consumers
- **SignalR groups:** `user:{userId}` (personal) and `admin:monitoring` (admin feed)
- **Idempotency:** deduplicate by `EventId` via `IEventDeduplicator` (PostgreSQL `processed_events`, INSERT ... ON CONFLICT DO NOTHING). Consumers inherit `BaseNotificationConsumer<T>` which guards before/after `HandleAsync`.
- **Health checks:** `/health` (liveness) + `/ready` (readiness, checks PostgreSQL + RabbitMQ via `BusHealthCheck`/`DatabaseHealthCheck`)
- **Serilog:** `{Timestamp} {Level} {Message} {Properties} {Exception}` format

## Naming Conventions
- Solution: `NotificationService.sln`
- Project: `TurnBasedGame.NotificationService.Api`
- Tests: `TurnBasedGame.NotificationService.Tests`
- Hub route: `/hubs/notifications`

## SignalR Client Methods (server → client push)
| Client Method | RabbitMQ Event Source | Recipients |
|---|---|---|
| `OnMessageReceived` | `chat-service.message-sent` | `user:{recipientId}` |
| `OnInviteReceived` | `chat-service.invite-created` | `user:{inviteeId}` |
| `OnInviteStatusChanged` | `chat-service.invite-accepted/declined/cancelled/expired` | `user:{inviterId}`, `user:{inviteeId}` |
| `OnGameStateChanged` | `game-service.game-turn-made` (`trigger: TurnMade`), `game-service.game-session-rolled-back` (`trigger: RolledBack`) | each participant `user:{playerId}` — their own per-player view |
| `OnSessionStarted` | `game-service.game-session-started` | each participant `user:{playerId}` — with their own view of the starting position |
| `OnSessionFinished` | `game-service.game-session-finished` | session participants (carries the full outcome) |
| `OnSystemBroadcast` | `chat-service.system-broadcast-sent` | conversation participants |
| `OnAdminFeedUpdated` | any of the above | `admin:monitoring` |

## Commits & versioning
- `type(scope): description`, single line, no body, no co-author. Scope = the area in this repo: `hubs`, `consumers`, `deduplication`, `health`, `deps`, `release`.
- Own SemVer in `<VersionPrefix>` (`Directory.Build.props`) + `CHANGELOG.md` + git tag `vX.Y.Z` when a feature/fix lands; a dependency-only bump goes under `### Dependencies` without a version bump.

## Build & Test Commands
```bash
dotnet build NotificationService.sln
dotnet test NotificationService.sln
dotnet format NotificationService.sln
```