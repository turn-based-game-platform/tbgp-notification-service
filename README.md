# tbgp-notification-service

Real-time notification delivery service for the Turn-Based Game Platform. Holds SignalR WebSocket connections and pushes events from RabbitMQ to connected clients.

## Stack
- .NET 10, C# 14
- ASP.NET Core Minimal APIs + SignalR
- MassTransit 8.3 + RabbitMQ (consumer only)
- Serilog + OpenTelemetry

## Build & Run
``bash
dotnet build NotificationService.sln
dotnet test NotificationService.sln
dotnet run --project src/NotificationService.Api
``

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| GET | /health | Liveness probe |
| GET | /ready | Readiness probe |
| WS | /hubs/notifications | SignalR hub |
