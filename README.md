<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/mark-dark.svg">
    <img alt="" src=".github/assets/mark-light.svg" width="96" height="96">
  </picture>
</p>

# Notification Service

Real-time notification delivery service for the Turn-Based Game Platform. Holds SignalR WebSocket connections and pushes events from RabbitMQ to connected clients.

## Stack

- **Runtime:** .NET 10, C# 14, ASP.NET Core Minimal APIs
- **Real-time:** ASP.NET Core SignalR
- **Messaging:** MassTransit 8.3, RabbitMQ (consumers, through the transactional inbox)
- **Database:** PostgreSQL 18; 17 at least — the built-in `C.UTF-8` collation — only the bus's own tables
- **Logging:** Serilog (structured, English-only)
- **Testing:** NUnit 4, FluentAssertions 7, MassTransit's test harness, Testcontainers (PostgreSQL, RabbitMQ — the platform's `ServiceTestContainers` / `TestImages`)

## What it pushes

Each RabbitMQ integration event is mapped to a SignalR client method on the personal `user:{userId}` group (and mirrored to `admin:monitoring`): new message, invite received / status changed, game started, game state changed (each participant gets **their own** server-filtered view on a turn or an admin rollback), game finished (with the full outcome), system broadcast (not delivered live yet: the event does not name the participants), ban. A redelivered event is pushed once (the transactional inbox), and every push carries the `eventId` of its event, so a client can drop a rare repeat.

## Settings

`appsettings.json` holds only the service's behaviour — the log levels, the retry ladder of the bus, the token audience, the console log — and is the same everywhere. A deployment's environment comes from its environment file, `/run/secrets/environment.json`, a JSON file shaped like `appsettings.json` and read over it when it exists, in any environment; the local stack gives the same keys as environment variables. A missing or invalid value stops the start, naming the key.

| Key | What |
|---|---|
| `ConnectionStrings:Default` | The service's PostgreSQL database (the bus's own tables) |
| `RabbitMQ:Host` | The broker: a host name, or an AMQP address with its credentials |
| `Auth:Authority` | The identity provider: https, or plain http only when it is local |
| `Serilog:WriteTo:Seq:Name`, `Serilog:WriteTo:Seq:Args:serverUrl` | The Seq sink (`Seq`) and its address, an absolute http or https one — optional: without the sink the logs go to the console alone |
| `Diagnostics:ApiDocument` | `true` publishes the API document (`/openapi/v1.json`) and the page that reads it (`/scalar/v1`, Scalar — nothing sent outward), anonymous; off without the key |
| `Diagnostics:StackTraces` | `true` puts an exception's stack into its error answer — a developer's setting; off without the key |
| `Telemetry:Endpoint` | The OpenTelemetry receiver's base address (OTLP over HTTP — Seq's is `http://<seq>/ingest/otlp`): the service's spans and metrics go there; nothing is shipped without it |
| `ForwardedHeaders:KnownNetworks`, `ForwardedHeaders:KnownProxies` | The edge proxies whose `X-Forwarded-*` headers are trusted — optional, none by default |

## Endpoints

| Method | Route | Purpose |
|---|---|---|
| GET | /health | Liveness probe |
| GET | /ready | Readiness probe |
| GET | /version | Build metadata |
| GET | /openapi/v1.json | The API document (its page: `/scalar/v1`) — where `Diagnostics:ApiDocument` publishes it |
| WS | /hubs/notifications | SignalR hub |

## Build & Test

Restoring takes the platform's packages from GitHub Packages, which asks for a token even for a public package — a
classic one with `read:packages`: [how to give it](https://github.com/turn-based-game-platform/tbgp-deploy#build-a-service-from-source).
The tests start their own containers: Docker must run.

```bash
dotnet build NotificationService.sln
dotnet test NotificationService.sln
```

A service runs within the whole platform: [the platform host](https://github.com/turn-based-game-platform/tbgp-platform-host)
starts every one with its environment on .NET Aspire, and [the release](https://github.com/turn-based-game-platform/tbgp-deploy#run-it-locally)
runs them from their images.

## License

AGPLv3
