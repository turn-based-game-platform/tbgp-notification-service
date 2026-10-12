using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Contracts.ChatService;
using Platform.Shared.Contracts.GameService;
using Platform.Shared.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Consumers;

namespace TurnBasedGame.NotificationService.Api;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configures MassTransit with a Kafka rider: 11 consumers across chat, game and
    /// identity topics. Consumer-only service — no Outbox, no producers.
    /// </summary>
    public static IServiceCollection AddNotificationMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var kafkaBootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

        services.AddMassTransit(cfg =>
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
            cfg.AddConsumer<UserBannedConsumer>();

            cfg.AddRider(rider => rider.UsingKafka((ctx, kafka) =>
            {
                kafka.Host(kafkaBootstrapServers);
                kafka.ClientId = "notification-service";

                kafka.TopicEndpoint<MessageSentEvent>("chat-service.message-sent", "notification-service",
                    e => e.ConfigureConsumer<MessageSentConsumer>(ctx));
                kafka.TopicEndpoint<InviteCreatedEvent>("chat-service.invite-created", "notification-service",
                    e => e.ConfigureConsumer<InviteCreatedConsumer>(ctx));
                kafka.TopicEndpoint<InviteAcceptedEvent>("chat-service.invite-accepted", "notification-service",
                    e => e.ConfigureConsumer<InviteAcceptedConsumer>(ctx));
                kafka.TopicEndpoint<InviteDeclinedEvent>("chat-service.invite-declined", "notification-service",
                    e => e.ConfigureConsumer<InviteDeclinedConsumer>(ctx));
                kafka.TopicEndpoint<InviteCancelledEvent>("chat-service.invite-cancelled", "notification-service",
                    e => e.ConfigureConsumer<InviteCancelledConsumer>(ctx));
                kafka.TopicEndpoint<InviteExpiredEvent>("chat-service.invite-expired", "notification-service",
                    e => e.ConfigureConsumer<InviteExpiredConsumer>(ctx));
                kafka.TopicEndpoint<SystemBroadcastSentEvent>("chat-service.system-broadcast-sent", "notification-service",
                    e => e.ConfigureConsumer<SystemBroadcastSentConsumer>(ctx));
                kafka.TopicEndpoint<GameSessionStartedEvent>("game-service.game-session-started", "notification-service",
                    e => e.ConfigureConsumer<GameSessionStartedConsumer>(ctx));
                kafka.TopicEndpoint<GameTurnMadeEvent>("game-service.game-turn-made", "notification-service",
                    e => e.ConfigureConsumer<GameTurnMadeConsumer>(ctx));
                kafka.TopicEndpoint<GameSessionFinishedEvent>("game-service.game-session-finished", "notification-service",
                    e => e.ConfigureConsumer<GameSessionFinishedConsumer>(ctx));
                kafka.TopicEndpoint<UserBannedEvent>("identity-service.user-banned", "notification-service",
                    e => e.ConfigureConsumer<UserBannedConsumer>(ctx));
            }));
        });

        return services;
    }
}