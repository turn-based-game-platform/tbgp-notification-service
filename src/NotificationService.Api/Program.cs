using Platform.Shared.Infrastructure;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Security;
using Platform.Shared.Web;
using Serilog;
using TurnBasedGame.NotificationService.Api;
using TurnBasedGame.NotificationService.Api.Data;
using TurnBasedGame.NotificationService.Api.Hubs;

// A container's health check runs this program with --healthcheck: it asks the running process's /ready and exits
// before anything below starts.
if (await ReadinessProbe.RunIfAskedAsync(args) is { } exitCode)
{
    return exitCode;
}

LoggingExtensions.ConfigurePlatformBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // First: the deployment's environment (addresses, connection strings, secrets) is the last configuration layer,
    // and every registration below reads its settings when it is added.
    builder.UsePlatformEnvironmentFile();

    builder.UsePlatformSerilog();

    builder.Services.AddOpenApi(options => options.UsePlatformDocument(
        "Notification service",
        "The realtime pushes to the player's and the admin's apps. Over HTTP only the process's probes and its build: the " +
        "pushes travel over the SignalR hub at `/hubs/notifications`, which this document does not describe."));

    // The one platform JSON policy for every channel here — HTTP, the bus and the SignalR pushes (wired onto the hub
    // protocol below).
    builder.Services.AddPlatformJson();
    builder.Services.AddPlatformWeb();

    // JWT validation + IUserContext (hub authorizes via the propagated Bearer token).
    builder.Services.AddPlatformSecurity(builder.Configuration);

    builder.Services.AddSignalR().AddPlatformJsonProtocol();
    builder.Services.AddSingleton<AccountConnections>();

    // The database holds only the bus's tables: the inbox that recognises a redelivered event.
    builder.Services.AddPlatformDbContext<NotificationDbContext>(builder.Configuration);
    builder.Services.AddPlatformInfrastructure();

    // MassTransit RabbitMQ consumers, through the transactional inbox, with the retry policy from Messaging:Retry.
    builder.Services.AddNotificationMessaging(builder.Configuration);

    var app = builder.Build();

    app.UsePlatformRequestLogging();

    // The error middleware first, so a failure anywhere below (authentication, the hub negotiation) and
    // every bodyless error status answer with the platform problem body.
    app.UsePlatformWeb();

    // The API document and the page that reads it, where the deployment publishes them (Diagnostics:ApiDocument).
    app.MapPlatformOpenApi();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHub<NotificationsHub>(NotificationsHub.Route);
    app.MapPlatformVersion("notification-service");

    // Apply EF Core migrations under a PostgreSQL advisory lock, so instances starting together never migrate at once.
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

return 0;

/// <summary>
/// Exposed for integration tests (WebApplicationFactory).
/// </summary>
public partial class Program { }
