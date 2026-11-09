# tbgp-notification-service

Real-time notification delivery service for the Turn-Based Game Platform. Holds SignalR WebSocket connections and pushes events from RabbitMQ to connected clients.

## Stack
- .NET 10, C# 14
- ASP.NET Core Minimal APIs + SignalR
- MassTransit 8.3 + RabbitMQ (consumers, through the transactional inbox)
- PostgreSQL (only the bus's own tables)
- Serilog + OpenTelemetry

## What it pushes
Each RabbitMQ integration event is mapped to a SignalR client method on the personal `user:{userId}` group (and mirrored to `admin:monitoring`): new message, invite received / status changed, game started, game state changed (each participant gets **their own** server-filtered view on a turn or an admin rollback), game finished (with the full outcome), system broadcast (not delivered live yet: the event does not name the participants), ban. A redelivered event is pushed once (the transactional inbox), and every push carries the `eventId` of its event, so a client can drop a rare repeat.

## Build & Run
```bash
dotnet build NotificationService.sln
dotnet test NotificationService.sln
dotnet run --project src/NotificationService.Api
```

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| GET | /health | Liveness probe |
| GET | /ready | Readiness probe |
| GET | /version | Build metadata |
| WS | /hubs/notifications | SignalR hub |
