using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Messaging;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Data;

namespace TurnBasedGame.NotificationService.Api;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configures MassTransit with RabbitMQ: 12 consumers across chat, game and identity events, through the
    /// platform's entry point for a service that only consumes — the platform JSON policy, one queue per consumer,
    /// the consumer retry policy from <c>Messaging:Retry</c>, one trace across the broker and the transactional
    /// inbox, which recognises a redelivered event by its message id so it is pushed once. No bus outbox: the service
    /// publishes nothing, so nothing polls an outbox it never writes to. The broker is <c>RabbitMQ:Host</c>, required.
    /// </summary>
    public static IServiceCollection AddNotificationMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services.AddPlatformMassTransitConsumers<NotificationDbContext>(configuration, cfg =>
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
