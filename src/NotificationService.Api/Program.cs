using MassTransit;
using Microsoft.EntityFrameworkCore;
using Platform.Shared.Contracts.ChatService;
using Platform.Shared.Contracts.GameService;
using Platform.Shared.Contracts.IdentityService;
using Platform.Shared.Web;
using Serilog;
using Serilog.Events;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Data;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Health;
using TurnBasedGame.NotificationService.Api.Hubs;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddPlatformOpenApi();
    builder.Services.AddPlatformWeb();

    // SignalR
    builder.Services.AddSignalR();

    // Utility DB for delivery deduplication (spec §2.4).
    var connectionString = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is required.");
    builder.Services.AddDbContext<NotificationDbContext>(options =>
        options.UseNpgsql(connectionString));
    builder.Services.AddScoped<IEventDeduplicator, EventDeduplicator>();

    // MassTransit Kafka consumers (consumer-only service — no Outbox, no producers).
    var kafkaServers = builder.Configuration["Kafka:BootstrapServers"]
        ?? throw new InvalidOperationException("Kafka:BootstrapServers is required.");
    builder.Services.AddMassTransit(cfg =>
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
            kafka.Host(kafkaServers);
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

    // Readiness: PostgreSQL + Kafka.
    builder.Services.AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>("postgres")
        .AddCheck<KafkaHealthCheck>("kafka");

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
        app.UsePlatformSwagger();

    app.MapHub<NotificationsHub>(NotificationsHub.Route);

    app.UsePlatformWeb();
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
