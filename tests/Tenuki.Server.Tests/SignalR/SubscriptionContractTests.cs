using Tenuki.Server.Tests.Clients;
using Tenuki.Server.Tests.Fixtures;
using Xunit;

namespace Tenuki.Server.Tests.SignalR;

public abstract class SubscriptionContractTests<TKey, TMessage>(ServerFixture fixture)
    : IClassFixture<ServerFixture>
{
    protected ServerFixture Fixture { get; } = fixture;

    protected abstract TKey CreateKey();

    protected abstract Task JoinAsync(
        TenukiClient client,
        TKey key,
        CancellationToken cancellationToken
    );

    protected abstract Task LeaveAsync(
        TenukiClient client,
        TKey key,
        CancellationToken cancellationToken
    );

    protected abstract TMessage CreateMessage(TKey key);
    protected abstract TMessage CreateAnotherMessage(TKey key);

    protected abstract Task<ReceivedMessage<TMessage, TMessage>?> WaitForAnyMessageAsync(
        TenukiClient client,
        CancellationToken cancellationToken
    );

    protected abstract Task<ReceivedMessage<TMessage, TMessage>?> WaitForMessageAsync(
        TenukiClient client,
        TMessage message,
        CancellationToken cancellationToken
    );

    [Fact]
    public async Task Client_Joining_Receives_Messages()
    {
        var key = CreateKey();

        await using var client = Fixture.CreateHubClient();
        await client.StartAsync(TestContext.Current.CancellationToken);
        await JoinAsync(client, key, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);

        var received = await WaitForMessageAsync(
            client,
            message,
            TestContext.Current.CancellationToken
        );

        Assert.NotNull(received);
    }

    [Fact]
    public async Task Non_Subscriber_Does_Not_Receive_Messages()
    {
        var key = CreateKey();

        await using var subscriber = Fixture.CreateHubClient();
        await using var nonSubscriber = Fixture.CreateHubClient();

        await subscriber.StartAsync(TestContext.Current.CancellationToken);
        await nonSubscriber.StartAsync(TestContext.Current.CancellationToken);
        await JoinAsync(subscriber, key, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);

        var received = await Task.WhenAll(
            WaitForMessageAsync(subscriber, message, TestContext.Current.CancellationToken),
            WaitForMessageAsync(nonSubscriber, message, TestContext.Current.CancellationToken)
        );

        Assert.NotNull(received[0]);
        Assert.Null(received[1]);
    }

    [Fact]
    public async Task Multiple_Subscribed_Clients_Receive_Messages()
    {
        var key = CreateKey();

        await using var client1 = Fixture.CreateHubClient();
        await using var client2 = Fixture.CreateHubClient();

        await client1.StartAsync(TestContext.Current.CancellationToken);
        await client2.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client1, key, TestContext.Current.CancellationToken);
        await JoinAsync(client2, key, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);

        var received = await Task.WhenAll(
            WaitForMessageAsync(client1, message, TestContext.Current.CancellationToken),
            WaitForMessageAsync(client2, message, TestContext.Current.CancellationToken)
        );

        Assert.All(received, Assert.NotNull);
    }

    [Fact]
    public async Task Client_Leaving_Does_Not_Affect_Other_Subscribers()
    {
        var key = CreateKey();

        await using var client1 = Fixture.CreateHubClient();
        await using var client2 = Fixture.CreateHubClient();
        await client1.StartAsync(TestContext.Current.CancellationToken);
        await client2.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client1, key, TestContext.Current.CancellationToken);
        await JoinAsync(client2, key, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);

        var receivedBefore = await Task.WhenAll(
            WaitForMessageAsync(client1, message, TestContext.Current.CancellationToken),
            WaitForMessageAsync(client2, message, TestContext.Current.CancellationToken)
        );

        Assert.All(receivedBefore, Assert.NotNull);

        await LeaveAsync(client2, key, TestContext.Current.CancellationToken);

        var messageAfter = CreateAnotherMessage(key);
        await Fixture.BroadcastMessageAsync(messageAfter, TestContext.Current.CancellationToken);

        var client1Received = await WaitForMessageAsync(
            client1,
            messageAfter,
            TestContext.Current.CancellationToken
        );

        Assert.NotNull(client1Received);

        var client2Received = await WaitForMessageAsync(
            client2,
            messageAfter,
            TestContext.Current.CancellationToken
        );

        Assert.Null(client2Received);
    }
}
