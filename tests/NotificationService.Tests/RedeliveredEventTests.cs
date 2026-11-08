using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Platform.Shared.Testing;
using Testcontainers.RabbitMq;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// An event the broker delivers twice reaches the player once: the service as it runs, on a real RabbitMQ and a real
/// PostgreSQL, with only the hub replaced so the pushes can be counted. The inbox itself is proven in the platform
/// libraries; this proves the service is wired to it.
/// </summary>
[TestFixture]
public sealed class RedeliveredEventTests
{
    // How long a second push would take to arrive if it were going to; the broker round trip is milliseconds.
    private static readonly TimeSpan StrayPushWindow = TimeSpan.FromSeconds(2);

    private readonly IHubContext<NotificationsHub, INotificationsClient> _hub = Substitute.For<IHubContext<NotificationsHub, INotificationsClient>>();
    private RabbitMqContainer _rabbitMq = null!;
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _rabbitMq = new RabbitMqBuilder(TestImages.RabbitMq).Build();
        await _rabbitMq.StartAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", SharedTestInfrastructure.ConnectionString);
            builder.UseSetting("RabbitMQ:Host", _rabbitMq.GetConnectionString());
            builder.ConfigureLogging(logging => logging.AddPlatformTestLogging());
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(_hub);
                services.Configure<MassTransitHostOptions>(options => options.WaitUntilStarted = true);
            });
        });

        // Starts the host: the migrations run and the bus connects.
        _ = _factory.Server;
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_rabbitMq is not null)
        {
            await _rabbitMq.DisposeAsync();
        }
    }

    private IBus Bus => _factory.Services.GetRequiredService<IBus>();

    [Test]
    public async Task RedeliveredEvent_ShouldBePushedOnce()
    {
        TestLog.Arrange("one event under one message id, and a recipient whose pushes are counted");
        var recipient = Guid.CreateVersion7();
        var group = PersonalGroupOf(recipient);
        var messageSent = MessageSentTo(recipient);
        var messageId = NewId.NextGuid();

        TestLog.Act("deliver it twice, as the broker does after a lost acknowledgement");
        await Bus.Publish(messageSent, context => context.MessageId = messageId);
        await Bus.Publish(messageSent, context => context.MessageId = messageId);

        TestLog.Assert("the player gets one push, and no second one follows");
        (await Eventually.TrueAsync(() => Pushes(group) > 0)).Should().BeTrue();
        await Task.Delay(StrayPushWindow);
        Pushes(group).Should().Be(1, "the second delivery is recognised by its message id");
    }

    [Test]
    public async Task TwoEvents_ShouldEachBePushed()
    {
        TestLog.Arrange("a recipient whose pushes are counted");
        var recipient = Guid.CreateVersion7();
        var group = PersonalGroupOf(recipient);

        TestLog.Act("publish two different events to them");
        await Bus.Publish(MessageSentTo(recipient));
        await Bus.Publish(MessageSentTo(recipient));

        TestLog.Assert("both are pushed: the inbox tells a repeat from a new event");
        (await Eventually.TrueAsync(() => Pushes(group) == 2)).Should().BeTrue();
    }

    private INotificationsClient PersonalGroupOf(Guid playerId)
    {
        var group = Substitute.For<INotificationsClient>();
        _hub.Clients.Group($"user:{playerId}").Returns(group);
        return group;
    }

    private static int Pushes(INotificationsClient group)
        => group.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(INotificationsClient.OnMessageReceived));

    private static MessageSentEvent MessageSentTo(Guid recipient) => new()
    {
        EventId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        CorrelationId = Guid.CreateVersion7(),
        ConversationId = Guid.CreateVersion7(),
        MessageId = Guid.CreateVersion7(),
        SenderId = Guid.CreateVersion7(),
        RecipientId = recipient,
        BodyPreview = "Hello!",
        SentAtUtc = DateTime.UtcNow
    };
}
