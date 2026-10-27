# Changelog

All notable changes to the Notification Service are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
