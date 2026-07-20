using MassTransit;
using Platform.Shared.Web;
using Serilog;
using Serilog.Events;
using TurnBasedGame.NotificationService.Api.Consumers;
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

    // MassTransit Kafka consumers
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

        cfg.UsingInMemory((ctx, bus) => bus.ConfigureEndpoints(ctx));
    });

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
        app.UsePlatformSwagger();

    app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
    app.MapGet("/ready", () => Results.Ok(new { status = "ready" }));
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
