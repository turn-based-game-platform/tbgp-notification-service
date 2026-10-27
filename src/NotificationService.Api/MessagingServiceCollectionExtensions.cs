using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Kernel.Serialization;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Consumers;

namespace TurnBasedGame.NotificationService.Api;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configures MassTransit with RabbitMQ: 12 consumers across chat, game and
    /// identity events. Consumer-only service — no Outbox, no producers (so the bus is wired here
    /// rather than via <c>AddPlatformMassTransit</c>, which brings the EF outbox).
    /// </summary>
    public static IServiceCollection AddNotificationMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rabbitMqHost = configuration["RabbitMQ:Host"] ?? "localhost";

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
            cfg.AddConsumer<GameSessionRolledBackConsumer>();
            cfg.AddConsumer<UserBannedConsumer>();

            cfg.UsingRabbitMq((ctx, rabbit) =>
            {
                rabbit.Host(rabbitMqHost);

                // The bus reads messages with the one platform JSON policy (registered by AddPlatformJson),
                // the same policy the producers write with.
                rabbit.ConfigureJsonSerializerOptions(options =>
                {
                    (ctx.GetService<PlatformJsonPolicy>() ?? PlatformJsonPolicy.Default).Apply(options);
                    return options;
                });

                rabbit.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}
