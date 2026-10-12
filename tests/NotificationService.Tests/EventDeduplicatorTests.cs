using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using TurnBasedGame.NotificationService.Api.Data;
using TurnBasedGame.NotificationService.Api.Deduplication;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class EventDeduplicatorTests
{
    private PostgreSqlContainer _container = null!;
    private NotificationDbContext _db = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("notification_service")
            .WithUsername("notification_service_user")
            .WithPassword("test")
            .Build();

        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<NotificationDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        _db = new NotificationDbContext(options);
        await _db.Database.EnsureCreatedAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _db.DisposeAsync();
        await _container.DisposeAsync();
    }

    [Test]
    public async Task MarkProcessed_ThenIsProcessed_ShouldReturnTrue()
    {
        var dedup = new EventDeduplicator(_db);
        var eventId = Guid.CreateVersion7();

        await dedup.MarkProcessedAsync(eventId);

        (await dedup.IsProcessedAsync(eventId)).Should().BeTrue();
    }

    [Test]
    public async Task IsProcessed_ForUnknownEvent_ShouldReturnFalse()
    {
        var dedup = new EventDeduplicator(_db);

        (await dedup.IsProcessedAsync(Guid.CreateVersion7())).Should().BeFalse();
    }

    [Test]
    public async Task MarkProcessed_Twice_ShouldNotDuplicate()
    {
        var dedup = new EventDeduplicator(_db);
        var eventId = Guid.CreateVersion7();

        await dedup.MarkProcessedAsync(eventId);
        await dedup.MarkProcessedAsync(eventId); // ON CONFLICT DO NOTHING

        var count = await _db.ProcessedEvents.CountAsync(e => e.EventId == eventId);
        count.Should().Be(1);
    }
}