# Changelog

All notable changes to the Notification Service are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.10.2] - 2026-12-23

### Changed

- CI: the pull request's checks and the release on a merge to `main` are the platform's own, one for every process —
  the organization's `.github`, called by its commit.
- CI: on the shared pipelines **2.0.0** — a pull request to `main` checks the version its merge would release; a
  release runs its gate with a token that only reads, stops on a version tagged on another commit, one not above the
  last or one whose release before never ran, and on a run again of its own commit finishes one cut short (only a
  missing page is made).

### Security

- **The workflows call every action by its commit**, not by a tag its author could move to other code, its version in
  a comment; Dependabot proposes the next one by a pull request (`.github/dependabot.yml`).
- **No long-lived token in the pipelines:** the platform's packages are read with the run's own token, not a personal
  access token kept as a secret.
- **The image carries the attestation of its build** (`actions/attest`, a provenance the release signs with the run's
  own identity, kept by GitHub): that the image is this workflow's build of this commit —
  `gh attestation verify oci://<the image>@<its digest> --owner turn-based-game-platform`.

### Dependencies

- **Platform.Shared 1.41.0** (breaking), past 1.39.2: the C# style comes with the shared checks — a namespace
  file-scoped and every statement's body in braces are errors, `var` and a primary constructor are suggested — where
  `.editorconfig` held it so far; a vulnerable package, transitive ones too, fails the restore — its settings are in
  `Directory.Packages.props`, as a restore reads none of a package's — and the shared checks hold them and
  `.editorconfig` to the platform's text. The code is the same.
- The build image `sdk:10.0.405-resolute` at the digest it was rebuilt under: the same SDK, the base system's updates.

## [0.10.1] - 2026-12-19

### Security

- **On the .NET security servicing release 10.0.16** (from 10.0.15; CVE-2026-128145, a denial of service): the
  platform's libraries 1.39.2, the .NET packages and the EF tool 10.0.16, the SDK 10.0.405, the runtime image
  `aspnet:10.0.16`, by digest.

### Changed

- **The image holds its own platform's files alone:** restored and published for the platform it is built for
  (`-a $TARGETARCH`), so a package's native files for any other platform stay out.
- The pull request's checks run with a token that reads the repository and nothing else.

## [0.10.0] - 2026-12-08

### Dependencies

- **Platform.Shared 1.39.1** (1.39.0 breaking), past 1.37.1: the service's spans and metrics go to the receiver its
  environment names (`Telemetry:Endpoint`) — a consumed message a trace of its steps under its publisher's, a probe and
  a background poll none — and its metrics: the runtime's, the requests', the database's, the bus's. Its own reference
  to OpenTelemetry's hosting package goes: the libraries bring it. A client gone while the service answers it with an
  error is a closed request (499), no longer two Errors and a request line "responded 500". Past 1.38.0 and 1.38.1 as
  well: the platform's own error codes as constants and two fixes of the API document.
- **TurnBasedGame.Contracts 1.4.0**, past 1.3.0: every event described; the events are the same.
- **Platform.Shared 1.37.1** (1.37.0 breaking), past 1.36.0: the API document is the process's own registration, named
  and described in the platform's one form, which its test holds; its page is Scalar at `/scalar/v1`, sending nothing
  outward, where it was Swagger UI at `/swagger`; a readiness check's status is a type of the platform's — what `/ready`
  writes is the same.
- **Platform.Shared 1.36.0**, past 1.35.0: a database failure no longer writes EF Core's own lines at Error — the host's
  line of the failure, with its stack, is the one; the HTTP client factory writes from Warning, so fetching the identity
  provider's signing keys no longer leaves its lines at Information; the hub reads a caller's account by the platform's
  one rule of a token's subject.

## [0.9.0] - 2026-12-02

### Added

- **What an account signs in with changed closes its connections:** on the Identity Service's
  `identity-service.account-credentials-changed` (a password changed or reset, an e-mail address changed) every hub
  connection the account has open on the instance closes, as on a closed account; its sessions end at the BFFs too, so
  it connects again only after signing in.

### Changed

- **What the service shows a developer is its deployment's setting, not its environment's name:** the API document and
  the page that reads it are published where `Diagnostics:ApiDocument` is on, and an error answer carries an exception's
  stack where `Diagnostics:StackTraces` is — both off without the key (they were on in Development). The document types
  every answer of the probes and the version, each error as the platform's problem.
- **The environment file is read when it exists, in any environment:** a deployment without it stops at the first key it
  misses, named, rather than at the file (it was required in Production); the Seq sink is the deployment's to name, its
  address then an absolute http or https one (it was required in Production).

### Dependencies

- Bumped `TurnBasedGame.Contracts` to **1.3.0**: the event of what an account signs in with changed (only added).
- Bumped `Platform.Shared.*` to **1.33.1**: the request log writes only the levels `Logging:LogLevel` lets through — at
  the default of Information a probe that answers is no longer written — and a start on an empty database logs no failed
  command of the migrations.
- Bumped `Platform.Shared.*` to **1.34.0** (breaking): the API document typed and published by setting, the stacks by
  setting, the environment file and the Seq sink no longer required in Production (above); its typed answers, numbers
  refused in quotes on HTTP too and the backend-for-frontend's changes reach no route of this service. The commit
  `/version` reports is read by the SDK's own Source Link: the repository's step that asked git for it is gone, and a
  test holds the stamp.

## [0.8.0] - 2026-11-29

### Changed

- **An account's access taken away closes its connections at once:** a ban — the player first told why on each of
  their connections —, a closed account, and the admin's rights taken (the admin's connections only) close what the
  account has open on the hub. A connection lived on past its token, pushes reaching a banned player. Each instance
  keeps its connections by account and takes these events on a queue of its own, as the connections are in its memory.
- **Every consumed event leaves a line** — its type, id and time, under the publisher's trace: a trace in the log
  viewer shows the push's step, which wrote nothing before.
- The hub no longer takes a closing connection out of its groups itself: SignalR does.

### Dependencies

- Bumped `Platform.Shared.*` to **1.33.0** (the line per consumed event; an expired token refused after 30 seconds) and
  `TurnBasedGame.Contracts` to **1.2.0** (the account's events), past 1.31.0 and 1.32.0, whose backend-for-frontend's
  package and error-answer helper this service does not use.

## [0.7.0] - 2026-11-27

### Added

- **A release page on GitHub for every version:** the main pipeline publishes it after the tag — the version's section of this changelog, the image by digest and the changes since the version before. A version without a section here stops the run before anything is published.
- **The platform's shared checks hold every project** (`Platform.Shared.Build`, a global package reference): the .NET
  analyzers as errors, the banned APIs (the clock read directly among them), the reference checks, the audit of
  vulnerable packages. Every pull request is read by gitleaks too: secrets and the platform's text rules, over its
  commits.

### Changed

- **The bus is built by the platform's entry point for a service that only consumes**
  (`AddPlatformMassTransitConsumers<NotificationDbContext>`): the same queues, retries, trace and transactional inbox —
  a redelivered event is still pushed once — but no bus outbox. The service publishes nothing, yet the full entry
  point polled an outbox it never wrote to and reported its age in `/ready`, which now checks the database and the bus
  only.

### Dependencies

- Bumped `Platform.Shared.*` to **1.30.0**, past 1.29.0 and 1.28.0: a request's body is at most 64 KB, a route is
  closed unless it says otherwise (`RouteAccessTests` holds the open ones to the probes and the hub to a signed-in
  caller), the probes are logged at Debug; nothing in this service's code changes.
- **One .NET SDK, pinned by `global.json`** (10.0.404), locally, in CI and in the image: the runner image also carries
  a newer SDK, which `dotnet` took without the file — its analyzers differ from the ones a developer runs.

## [0.6.0] - 2026-11-21

### Added

- **Docker learns that the service is ready, not only started:** the image's health check runs the service itself with
  `--healthcheck`, which asks the running process's `/ready` on the loopback and exits 0 or 1 without starting
  (`Platform.Shared.*` **1.27.0**; the image has no shell, so the check is the service) — every 5 seconds in its first
  minute, every 30 seconds after. `docker compose up --wait` and `depends_on: service_healthy` wait for it.

### Dependencies

- Bumped `Platform.Shared.*` to **1.27.0** (the readiness probe), past 1.26.0 (the object storage, which this service
  does not use).
- CI: the main pipeline's Docker actions move to the versions that run on Node.js 24 (`docker/setup-buildx-action@v4`,
  `docker/login-action@v4`, `docker/build-push-action@v7`); the earlier ones ran on Node.js 20, which GitHub's runners
  deprecated.

## [0.5.0] - 2026-11-20

### Added

- The service image: a two-stage `Dockerfile` — built in the .NET SDK image, run on the chiseled ASP.NET Core 10.0.15
  runtime (no shell, a non-root user), both base images pinned by digest; the package-feed token is a BuildKit secret
  that never lands in a layer.
- The main pipeline: a merge to `main` runs the gate again, pushes the image to GHCR (tags: the version and
  `sha-<commit>`) and puts the annotated tag `vX.Y.Z`, naming the image digest, on the merge commit; a version already
  tagged stops the run, so every merge to `main` carries a new version.

### Changed

- **A deployment's environment comes from its environment file** (`Platform.Shared.*` **1.25.0**): the service reads `/run/secrets/environment.json` over `appsettings.json` as its last configuration layer, and in Production it does not start without it. `appsettings.json` keeps only the behaviour — the log levels, the retry ladder, the token audience, the console log: the database, the broker, the identity provider and Seq left it with their `localhost` defaults, so a deployment that forgets one stops at start, naming the key, instead of reaching for `localhost`. The local stack gives the same keys as environment variables.
- **A missing connection string is named at start:** the committed `ConnectionStrings:Default` was an empty string, which passed the service's own check, and without the database's address the service failed later in the driver, at its first migration, naming nothing. The database registration now reads the key itself and refuses a missing or empty one by its name.
- **The logs go to Seq when the environment names it:** in Production `Serilog:WriteTo:Seq:Args:serverUrl` is required, elsewhere optional — the tests no longer ship their logs to a local Seq.
- **The identity provider's address decides whether its metadata needs https:** `Auth:RequireHttpsMetadata` is gone — an `Auth:Authority` on https is reached over https only, plain http is accepted only for a local one.

### Fixed

- **The service ran in Production on a developer's machine.** It had no launch profile (`Properties/launchSettings.json`), unlike the other services, and the local orchestration takes a project's environment from it: its `appsettings.Development.json` was never read (Information instead of Debug in the logs) and its OpenAPI document was not served. The profile starts it in Development on port 5103, under the local stack and under `dotnet run` alike.

### Security

- **Each package is restored from one source only** (`packageSourceMapping` in `nuget.config`): `Platform.Shared.*`
  from the platform's feed, `TurnBasedGame.*` from the product's, everything else from nuget.org — the image's build
  too. NuGet took a package from whichever source answered first, so the same id and version published on nuget.org
  could have reached a build (the warning NU1507 said so).

### Dependencies

- Moved the .NET packages to the security servicing release **10.0.15** (from 10.0.13), the local `dotnet-ef` tool with them.
- Bumped `Platform.Shared.*` to **1.23.1** (its own .NET packages on 10.0.15; nothing changes here), then **1.25.0** (the environment file; the database read by its registration; https from the identity provider's address; Seq required in Production).

## [0.4.0] - 2026-11-09

### Changed

- **Explicit nulls in the pushes** (`Platform.Shared.*` **1.10.0**): SignalR payloads write a null property as `"field": null` instead of omitting it, matching the HTTP and bus contracts. Clients reading a missing and a null field the same way are unaffected.
- **One error contract for the frontend** (`Platform.Shared.*` **1.11.0**): every error status this service answers — an unauthenticated hub negotiation (401), a forbidden call (403), an unknown route (404) — carries a problem body with `errorCode` + `traceId`, and the error middleware runs first, so a failure in authentication answers with a problem body, not an empty 500.
- **A redelivered event is recognised by the platform's transactional inbox**, by its message id, so it is pushed once. The service's own check (look, handle, mark — two deliveries at once both passed it) is gone, with `BaseNotificationConsumer` and the `processed_events` table: the database holds only the bus's tables. `/ready` also reports the outbox (`degraded` once an event has waited longer than `Messaging:Outbox:MaxAge`, 1 minute). A push is not part of the transaction: if the commit fails after it, the redelivered event is pushed again — a rare duplicate, never a lost push. `InitialCreate` was regenerated (reset the local database once).
- **Every push carries the id of its event** (`eventId`, to the player and in the admin feed): a push may rarely arrive twice, and a client drops a repeat by this id.
- **Every push has a declared shape** (a strongly typed hub, `INotificationsClient`): the client methods keep their names and the payloads their fields; a rollback's `OnGameStateChanged` now carries `actedByParticipantId` as an explicit `null`.
- **The bus is built by the platform's entry point** (`AddPlatformMassTransit<NotificationDbContext>`) instead of by hand: consumer retries, configured (`Messaging:Retry`: 1 s, 5 s, 15 s) — a transient failure of a push (SignalR, the database) is retried instead of moving the event to `_error` at once; a consumer logs under the trace of the request that raised the event. **Queue names change** to the platform's namespaced form, as in the other services: a long-lived broker keeps the old queues bound, and they collect every event with no consumer, so delete them once.
- **Readiness on the platform's checks** (`Platform.Shared.*` **1.13.0**): the database is probed with a query on a connection of its own, outside the pool, within 3 seconds; a broker outage is reported `degraded` and the service stays ready — the hub keeps its connections and the consumers resume when the broker is back (the service's own bus check made it unready).
- **The client's address behind a proxy** is read from `X-Forwarded-For` only when the request comes from a proxy listed in `ForwardedHeaders:KnownProxies` / `ForwardedHeaders:KnownNetworks` (none by default — the header is ignored), so the logs see the player, not the proxy (`Platform.Shared.*` **1.14.0**).
- **The service does not start without its settings** (`Platform.Shared.*` **1.17.0**): the `Auth` section (the identity provider's absolute address, the audience) and `RabbitMQ:Host` are required — a missing or invalid value stops the start with the key's name, instead of a silent fallback to `localhost` that would reject every token in production.
- **The service starts only on the platform's database** (`Platform.Shared.*` **1.18.0**): UTF-8, collated by PostgreSQL's built-in `C.UTF-8` provider (PostgreSQL 17+) — otherwise it stops before its migrations, naming what differs. **Reset the local database's volume** (a cluster created with the image's default is collated by libc).
- **Log levels come only from `Logging:LogLevel`** (`Platform.Shared.*` **1.16.0**): Serilog writes, it no longer filters (`Serilog:MinimumLevel` is gone); the request log writes a request as Information, a slow one as a Warning and a 5xx as an Error.

### Fixed

- **An admin could miss the live admin feed:** the hub read only the first `scope` claim, so a token carrying one claim per scope left the admin out of `admin:monitoring`. Every `scope` claim is read now.
- **A crash at startup exited with code 0:** the startup failure was logged and swallowed, so an orchestrator saw a clean exit and would not restart the service. The failure is now rethrown and the process exits with an error.
- **A database that stopped answering held the readiness probe:** the old check ran on the service's own DbContext with no time bound of its own, so `/ready` waited for the driver's timeouts.
- **A request the client aborted is no longer logged as an error**, and a temporarily unreachable database answers `503 General.ServiceUnavailable` with `Retry-After`, not 500 (`Platform.Shared.*` **1.14.0**).

### Removed

- The unused `EventDeduplicationFilter`: it was never applied to an endpoint, while its comment said it was applied to every one.
- The service's own `DatabaseHealthCheck` and `BusHealthCheck`: the platform registers both checks.

### Dependencies

- Bumped `Platform.Shared.*` to **1.10.0**, then **1.11.0**, then **1.13.0**, then **1.19.0**, then **1.20.0** (no request of this service carries an enum), then **1.21.0** (a rejection is logged without a stack), then **1.22.0** (a test helper of the BFFs, nothing changes here), then **1.23.0** (the tests' containers and readiness host now come from `Platform.Shared.Testing`, which also brings the PostgreSQL container package); the readiness test uses `Platform.Shared.Testing` and `Microsoft.AspNetCore.Mvc.Testing`; the tests run on the platform's PostgreSQL 18.3, created as the platform's (they ran on PostgreSQL 16), on its RabbitMQ 4.3 where a real broker matters and elsewhere on an unreachable broker instead of the local one.
- Dropped the `Microsoft.Extensions.Diagnostics.HealthChecks` package reference: the ASP.NET Core shared framework already ships it (build warning NU1510).
- CI: the PR pipeline runs on `ubuntu-24.04` (pinned deliberately) with `actions/checkout@v7` and `actions/setup-dotnet@v6` (Node 24); the format gate also runs the analyzers.

## [0.3.0] - 2026-10-27

### Added

- **Rollback push** — new consumer of `game-service.game-session-rolled-back` (12 consumers now): each participant gets `OnGameStateChanged { trigger: "RolledBack", …, view }` with their own view of the restored state.

### Changed

- **Realtime per-player game-state push.** The game-turn consumer now pushes **`OnGameStateChanged { trigger: "TurnMade", gameSessionId, gameType, stepNumber, actedByParticipantId, currentTurnParticipantId, view }`** to each participant's `user:{playerId}` group with that player's own server-filtered view, instead of a single viewless `OnTurnMade` to the next player only. A client handles both triggers by replacing its view. Multi-device is covered — `user:{id}` spans all of a player's connections.
- `OnSessionStarted` now goes to each participant with their own view of the starting position; `OnSessionFinished` carries the full outcome (`reason` + per-player `results`).
- **One JSON policy.** The service registers `AddPlatformJson()`; SignalR pushes use it via `AddPlatformJsonProtocol()`, and the (hand-wired, consumer-only) bus now reads with it too — before, the policy did not reach this bus at all.

### Dependencies

- Bumped `TurnBasedGame.Contracts` to **1.1.0** (per-player `Views` on the started / turn-made events, the new rolled-back event, `Reason`/`Results` on the finished event).
- Bumped `Platform.Shared.*` to **1.9.0** (unified platform JSON policy: the message bus now deserializes with the platform defaults; readers still accept the previous form, so in-flight messages stay readable).

## [0.2.0] - 2026-10-27

### Changed

- Product integration events now come from the new **`TurnBasedGame.Contracts`** package (moved out of `Platform.Shared.Contracts`); bumped `Platform.Shared.*` to **1.7.0**. Behaviour unchanged; the MassTransit message urn moved to the `TurnBasedGame.Contracts.*` namespace.

### Dependencies

- Bumped `Platform.Shared.*` to **1.8.0** (typed error contract in the shared `IExceptionHandler`; this service relays events and has no HTTP error surface of its own — no behavioural change here).

## [0.1.0] - 2026-10-25

Baseline — the functionally-complete, green service at the start of continuous changelog tracking.

### Added

- **SignalR hub** (`/hubs/notifications`): the sole holder of WebSocket connections to the frontend; no business domain, pure event-to-push mapping (requirement B.1 isolation).
- **RabbitMQ consumers (consume-only):** push to `user:{userId}` and `admin:monitoring` groups — `OnMessageReceived`, `OnInviteReceived`, `OnInviteStatusChanged`, `OnTurnMade`, `OnSessionStarted`, `OnSessionFinished`, `OnSystemBroadcast`, and `OnAdminFeedUpdated` (admin feed for any of the above).
- **Idempotent delivery:** deduplicate by `EventId` (`processed_events`, INSERT … ON CONFLICT DO NOTHING) via `IEventDeduplicator`; consumers inherit `BaseNotificationConsumer<T>`.
- **No REST** beyond `/health` + `/ready` (readiness checks PostgreSQL + RabbitMQ). Utility PostgreSQL DB for dedup only.
- **Platform conventions:** EF Core 10 + Npgsql (dedup table only), Serilog, MassTransit 8.3 consumer.
