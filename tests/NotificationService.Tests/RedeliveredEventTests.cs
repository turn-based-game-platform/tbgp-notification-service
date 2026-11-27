using System.Collections.Concurrent;
using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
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
    private readonly IHubContext<NotificationsHub, INotificationsClient> _hub = Substitute.For<IHubContext<NotificationsHub, INotificationsClient>>();
    private readonly FinishedDeliveries _deliveries = new();
    private RabbitMqContainer _rabbitMq = null!;
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _rabbitMq = new RabbitMqBuilder(TestImages.RabbitMq).Build();
        await _rabbitMq.StartAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UsePlatformTestHost(SharedTestInfrastructure.ConnectionString);

            // This fixture's broker is real: it overrides the unreachable one of the test host.
            builder.UseSetting("RabbitMQ:Host", _rabbitMq.GetConnectionString());
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(_hub);
                services.AddReceiveObserver(_ => _deliveries);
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

        TestLog.Assert("once both deliveries are done, the player has one push");
        (await Eventually.TrueAsync(() => _deliveries.Done(messageId) == 2)).Should().BeTrue();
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

    /// <summary>
    /// The deliveries the bus has finished — received and acknowledged to the broker — by message id: once a delivery
    /// counts here, whatever it was going to push is pushed, so a test watches for it instead of waiting.
    /// </summary>
    private sealed class FinishedDeliveries : IReceiveObserver
    {
        private readonly ConcurrentDictionary<Guid, int> _done = new();

        public int Done(Guid messageId) => _done.GetValueOrDefault(messageId);

        public Task PostReceive(ReceiveContext context)
        {
            if (context.GetMessageId() is { } messageId)
            {
                _done.AddOrUpdate(messageId, 1, (_, count) => count + 1);
            }

            return Task.CompletedTask;
        }

        public Task PreReceive(ReceiveContext context) => Task.CompletedTask;

        public Task PostConsume<T>(ConsumeContext<T> context, TimeSpan duration, string consumerType)
            where T : class => Task.CompletedTask;

        public Task ConsumeFault<T>(ConsumeContext<T> context, TimeSpan duration, string consumerType, Exception exception)
            where T : class => Task.CompletedTask;

        public Task ReceiveFault(ReceiveContext context, Exception exception) => Task.CompletedTask;
    }
}
