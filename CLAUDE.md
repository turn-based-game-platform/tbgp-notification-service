# tbgp-notification-service — AI Agent Instructions

## Project Type
.NET 10 microservice — SignalR hub + RabbitMQ consumers. No business domain; its PostgreSQL database holds only the bus's own tables.

## Domain Responsibility
Sole holder of SignalR WebSocket connections to frontend clients. Subscribes to all RabbitMQ integration events and pushes events to the appropriate user/group via SignalR. No business logic — pure event-to-push mapping.

## Technology Stack
- **Runtime:** .NET 10, C# 14
- **Real-time:** ASP.NET Core SignalR
- **Messaging:** MassTransit 8.3, RabbitMQ — consumers, through the platform's transactional inbox
- **Persistence:** EF Core 10 + Npgsql (PostgreSQL 18; 17 at least — the built-in `C.UTF-8` collation) — only MassTransit's `inbox_state`, `outbox_message` and `outbox_state`
- **Logging:** Serilog (structured, English-only messages)
- **Testing:** NUnit 4, FluentAssertions 7, MassTransit TestHarness, Testcontainers (PostgreSQL, RabbitMQ — the platform's `ServiceTestContainers` / `TestImages`)

## Forbidden Patterns
- **Controllers** — Minimal APIs only
- **Business logic** — this service does not own any domain; it only relays events
- **RabbitMQ producing** — this service only consumes for now
- **try/catch in endpoints** — centralized `IExceptionHandler` via `Platform.Shared.Web`

## Architectural Rules
- **Single project:** no Domain/Application/Infrastructure layers — just Api with Hub + Consumers
- **SignalR groups:** `user:{userId}` (personal — the token's subject, read by the platform's `TokenSubject.Of`) and `admin:monitoring` (admin feed), named only in `NotificationGroups`
- **Pushes:** a strongly typed hub (`Hub<INotificationsClient>`): a method's name is the client method the frontend subscribes to, its argument a declared record (`NotificationPushes`, `AdminFeedEntries`), its last parameter the token of the write (the consume context's). Every record derives from `Push`, so a push cannot leave without `eventId`. No client method or payload is written by hand as a string or an anonymous object. The client methods and the push records are the frontend's contract and are described whole. An invite's events push one way (`InvitePushes`: a new status to both players, every event an entry of the admin feed)
- **One instance:** with no SignalR backplane, a push reaches only the connections of the instance that consumed its event, so the service runs as one instance; a second needs a queue of each instance's own for every push (as `AccountAccessEndedConsumer` has) or a backplane, and the SignalR negotiation kept to one instance (WebSockets without it, or affinity at the BFFs) — decided when the service gets a second instance
- **Access:** every route requires a signed-in caller unless it declares `.AllowAnonymous()` (the platform's fallback policy) — only the probes and the build do (`/health`, `/ready`, `/version`; the API document too, where the deployment publishes it); the hub takes only a signed-in caller. `RouteAccessTests` holds both
- **The API document:** `MapPlatformOpenApi()`, with no check of the environment around it, publishes the document (`/openapi/v1.json`) and its page where `Diagnostics:ApiDocument` is on — off without the key, whatever the environment's name. It holds the probes and the version, typed by the platform libs (the hub is SignalR's, outside it); `ApiDocumentTests` holds it whole — every answer of a named type, every error the platform's problem
- **Admin group:** membership of `admin:monitoring` comes from the token's `platform.admin` scope; every `scope` claim is read, as a token may carry one claim per scope
- **An account's access taken away closes its connections:** a connection lives on past its token, so each instance keeps its open connections by account (`AccountConnections`, filled and emptied by the hub; SignalR takes a closed connection out of its groups by itself) and `AccountAccessEndedConsumer` closes them on the Identity Service's events — a ban (the player is first told why, `OnUserBanned`, on each of its connections), a closed account, what it signs in with changed (a password, an e-mail address), and the admin's rights taken (its admin connections only). The connections are in an instance's memory, so that consumer takes every event on a queue of each instance's own, which the broker deletes once the instance is gone (auto-delete; not MassTransit's temporary endpoint, with which the service did not start — `AccountAccessEndedConsumerDefinition`); the BFFs end the account's sessions on the same events, so it cannot connect again
- **Idempotency:** the platform's transactional inbox (`AddPlatformMassTransitConsumers<NotificationDbContext>`) recognises a redelivered event by its message id for 30 minutes after handling it (MassTransit's default `DuplicateDetectionWindow`; its cleanup service then removes the row), so consumers are plain `IConsumer<T>`. A push is not part of the transaction: if the commit fails after it, the redelivered event is pushed again — a rare duplicate, never a lost push. Every push carries the `eventId` of its event, and a client drops a repeat by it
- **The database:** UTF-8, the built-in `C.UTF-8` collation (platform libs check it before the migrations; another database stops the start). The tests start one PostgreSQL for the run (`SharedTestInfrastructure`, with `ServiceTestContainers` — the local stack's versions) and run one fixture at a time (`LevelOfParallelism(1)`); a fixture that needs a real broker starts its own (`RedeliveredEventTests`)
- **Settings:** `appsettings.json` holds only the service's behaviour (log levels, the retry ladder, the token audience, the console log), and `SettingsTests` keeps it so. The deployment's environment — `ConnectionStrings:Default`, `RabbitMQ:Host`, `Auth:Authority`, the Seq sink, and what the process shows a developer (`Diagnostics:ApiDocument` — the API document; `Diagnostics:StackTraces` — an exception's stack in its error answer; both off without the key), `Telemetry:Endpoint` (where its spans and metrics go — none without it) — comes from the environment file (`UsePlatformEnvironmentFile`, the first call after the builder: `/run/secrets/environment.json`, read when it exists, in any environment); the local stack gives the same keys as environment variables. The platform libs check them at start — a missing or invalid value stops the start with the key's name (a deployment without its file stops at the first key it misses, `EnvironmentFileTests`), no `localhost` fallback in code; `Auth:Authority` is https, or plain http only when it is local; a Seq sink the configuration names needs an absolute http or https address, and without it the logs go to the console alone. A test host starts with `UsePlatformTestHost` (the run's database, the unreachable test broker, a local identity provider address nothing calls, the API document published); a fixture that needs a real broker sets `RabbitMQ:Host` after it
- **The bus:** the platform's entry point for a service that only consumes (`AddPlatformMassTransitConsumers<NotificationDbContext>`): one queue per consumer under the platform's namespaced name, retries on the ladder of `Messaging:Retry` (1 s, 5 s, 15 s), one trace across the broker, the transactional inbox — and no bus outbox, since the service publishes nothing. An old queue without the namespace, on a long-lived broker, is deleted by hand
- **The shared checks:** `Platform.Shared.Build` is a global package reference — analyzers as errors, the C# style (a file-scoped namespace and braces as errors, `var` and a primary constructor suggested; the restore's settings in `Directory.Packages.props` and `.editorconfig` the platform's text — a restore and an editor read no package, the build checks both), the banned APIs (no `DateTime.UtcNow`, no `Guid.NewGuid` in code), the reference checks, the audit of vulnerable packages
- **Errors:** centralized `IExceptionHandler` (`Platform.Shared.Web`); `UsePlatformWeb()` runs first in the pipeline, right after `UsePlatformRequestLogging()`, so every error status carries `errorCode` + `traceId`
- **Health checks:** `/health` (liveness, no deps) + `/ready` (readiness from the platform registrations: PostgreSQL — hard; the bus — `degraded`, the service stays ready; no outbox check — nothing is published). The image's `HEALTHCHECK` runs the service itself with `--healthcheck` (exec form — the chiseled image has no shell): `Program.cs`'s first statement, `ReadinessProbe.RunIfAskedAsync`, asks the running process's `/ready` on the loopback and exits 0 or 1 without starting — so Docker knows the service is ready, not only started
- **Serilog:** structured events — the console sink of `appsettings.json` (Serilog's own template) and, in a deployment, Seq; levels only from `Logging:LogLevel` (Serilog writes, it does not filter). The service writes no line of its own: every consumed event leaves the platform's line (its type, id and time, under the publisher's trace — `Platform.Shared.Messaging.ConsumeLog`), so a trace shows the push's step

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
| `OnSystemBroadcast` | `chat-service.system-broadcast-sent` | conversation participants — not delivered live yet: the event does not name them, and the push goes to a group nobody is in |
| `OnUserBanned` | `identity-service.user-banned` | each of the player's own connections (then closed) |
| `OnAdminFeedUpdated` | any of the above | `admin:monitoring` |

## Commits & versioning
- `type(scope): description`, single line, no body, no co-author. Scope = the area in this repo: `hubs`, `consumers`, `messaging`, `logging`, `health`, `schema`, `fixtures`, `docker`, `workflows`, `deps`, `release`; a document — `readme`, `claude`, `changelog`, and `comments`.
- **The pull request's checks** (`.github/workflows/pr-pipeline.yml`, on a pull request to `develop` or `main` — the platform's own, one for every process: `process-pr.yml` of the organization's `.github`, called by its commit; the job `checks / build-test-format`, required by the branch's ruleset): restore (the platform's packages read with the run's own token), gitleaks over the pull request's commits (the platform's text rules from the shared checks' package, extending `.gitleaks.toml`; the image pinned by digest), build, the format gate (whitespace, style, analyzers), the tests, and on a pull request to `main` the version its merge would release, as the release checks it (the call names the release's project). The SDK is the one `global.json` names, in CI and in the image too. Every action a workflow calls is pinned by its commit, its version in a comment, which Dependabot moves on (`.github/dependabot.yml`).
- Own SemVer in `<VersionPrefix>` (`Directory.Build.props`) + `CHANGELOG.md`. Every merge to `main` releases the service: `.github/workflows/main-pipeline.yml` — the organization's `process-main.yml`, called by its commit — runs the gate again with a token that only reads, builds the image from the `Dockerfile` (two stages; the run's token for the package feeds is a BuildKit secret), pushes it to GHCR (tags: the version and `sha-<commit>`) with the attestation of its build (`actions/attest`, kept by GitHub — `gh attestation verify oci://<image>@<digest> --owner turn-based-game-platform`) and tags the merge commit `vX.Y.Z` (annotated, naming the image digest), then publishes the version's release page on GitHub (its `CHANGELOG.md` section, the image by digest, the changes since the version before). A version tagged on another commit, one not above the last, one without its changelog section or one whose section before is not the last release (GitHub keeps one pending run of a release and drops the one before it for the next, so a release that never ran is run first) stops it before anything is published — so every merge to `main` carries a new version, a dependency-only change included; a run again on the commit of its own tag finishes a release cut short (only a missing page is made). Merges to `develop` are not tagged; changes gather under `## [Unreleased]`.

## Build & Test Commands
```bash
dotnet build NotificationService.sln
dotnet test NotificationService.sln
dotnet format NotificationService.sln
```