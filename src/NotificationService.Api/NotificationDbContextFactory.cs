using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Platform.Shared.Infrastructure.Persistence;
using TurnBasedGame.NotificationService.Api.Data;

namespace TurnBasedGame.NotificationService.Api;

/// <summary>
/// Design-time factory for <see cref="NotificationDbContext"/>, used by `dotnet ef` to
/// generate migrations without running the application.
/// </summary>
public sealed class NotificationDbContextFactory : IDesignTimeDbContextFactory<NotificationDbContext>
{
    public NotificationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<NotificationDbContext>()
            .UsePlatformNpgsql("Host=localhost;Port=5432;Database=notification_service;Username=notification_service_user;Password=dev")
            .Options;

        return new NotificationDbContext(options);
    }
}
