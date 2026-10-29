using Microsoft.EntityFrameworkCore;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Security;
using Platform.Shared.Web;
using Serilog;
using TurnBasedGame.NotificationService.Api;
using TurnBasedGame.NotificationService.Api.Data;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

LoggingExtensions.ConfigurePlatformBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.UsePlatformSerilog();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddPlatformOpenApi();

    // The one platform JSON policy for every channel here — HTTP, the bus and the SignalR pushes (wired
    // onto the hub protocol below). A central override, if ever needed, goes here and nowhere else.
    builder.Services.AddPlatformJson();
    builder.Services.AddPlatformWeb();

    // JWT validation + IUserContext (hub authorizes via the propagated Bearer token).
    builder.Services.AddPlatformSecurity(
        builder.Configuration["Auth:Authority"] ?? "http://localhost:5100",
        builder.Configuration["Auth:Audience"] ?? "turn-based-game-platform",
        builder.Configuration.GetValue<bool>("Auth:RequireHttpsMetadata"));

    // SignalR — pushes are serialized with the platform JSON policy, same shape as HTTP and the bus.
    builder.Services.AddSignalR().AddPlatformJsonProtocol();

    // Utility DB for delivery deduplication (spec §2.4).
    var connectionString = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is required.");
    builder.Services.AddDbContext<NotificationDbContext>(options =>
        options.UseNpgsql(connectionString));
    builder.Services.AddScoped<IEventDeduplicator, EventDeduplicator>();

    // MassTransit RabbitMQ consumers (consumer-only service — no Outbox, no producers) with the retry
    // policy from Messaging:Retry.
    builder.Services.AddNotificationMessaging(builder.Configuration);

    // Readiness: the platform's database check (the DbContext is registered without AddPlatformDbContext, so
    // it is added here); the bus check comes with the platform MassTransit registration.
    builder.Services.AddHealthChecks().AddPlatformDatabaseCheck(connectionString);

    var app = builder.Build();

    app.UsePlatformRequestLogging();

    // The error middleware first, so a failure anywhere below (authentication, the hub negotiation) and
    // every bodyless error status answer with the platform problem body.
    app.UsePlatformWeb();

    if (app.Environment.IsDevelopment())
    {
        app.UsePlatformSwagger();
    }

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHub<NotificationsHub>(NotificationsHub.Route);
    app.MapPlatformVersion("notification-service");

    // Apply EF Core migrations with a PostgreSQL advisory lock (blueprint §8.5).
    app.ApplyMigrations<NotificationDbContext>();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");

    // Rethrow so the process exits with a failure code: swallowed, a crash at startup would look like a
    // clean exit, and the orchestrator would not restart the service.
    throw;
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>
/// Exposed for integration tests (WebApplicationFactory).
/// </summary>
public partial class Program { }
