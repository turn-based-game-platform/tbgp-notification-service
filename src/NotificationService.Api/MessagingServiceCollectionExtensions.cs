using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Messaging;
using TurnBasedGame.NotificationService.Api.Consumers;

namespace TurnBasedGame.NotificationService.Api;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configures MassTransit with RabbitMQ: 12 consumers across chat, game and identity events, through the
    /// platform's consumer-only entry point — the platform JSON policy, one queue per consumer, the consumer
    /// retry policy from <c>Messaging:Retry</c> and one trace across the broker. Consumer-only service — no
    /// outbox, no producers; a redelivered event is skipped by its <c>EventId</c> (<c>processed_events</c>).
    /// </summary>
    public static IServiceCollection AddNotificationMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rabbitMqHost = configuration["RabbitMQ:Host"] ?? "localhost";

        return services.AddPlatformMassTransitConsumers(rabbitMqHost, cfg =>
        {
            cfg.AddConsumer<MessageSentConsumer>();
            cfg.AddConsumer<InviteCreatedConsumer>();
            cfg.AddConsumer<InviteAcceptedConsumer>();
            cfg.AddConsumer<InviteDeclinedConsumer>();
            cfg.AddConsumer<InviteCancelledConsumer>();
            cfg.AddConsumer<InviteExpiredConsumer>();
            cfg.AddConsumer<SystemBroadcastSentConsumer>();
            cfg.AddConsumer<GameSessionStartedConsumer>();
            cfg.AddConsumer<GameTurnMadeConsumer>();
            cfg.AddConsumer<GameSessionFinishedConsumer>();
            cfg.AddConsumer<GameSessionRolledBackConsumer>();
            cfg.AddConsumer<UserBannedConsumer>();
        });
    }
}
