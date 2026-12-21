using Tenuki.Server.Tests.Fixtures;
using Xunit;

namespace Tenuki.Server.Tests.SignalR;

public abstract class KeyedSubscriptionContractTests<TKey, TMessage>(ServerFixture fixture)
    : SubscriptionContractTests<TKey, TMessage>(fixture)
{
    [Fact]
    public async Task Subscriber_To_Another_Key_Does_Not_Receive_Messages()
    {
        var key = CreateKey();
        var otherKey = CreateKey();

        Assert.NotEqual(key, otherKey);

        await using var client1 = Fixture.CreateHubClient();
        await using var client2 = Fixture.CreateHubClient();

        await client1.StartAsync(TestContext.Current.CancellationToken);
        await client2.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client1, key, TestContext.Current.CancellationToken);
        await JoinAsync(client2, otherKey, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);

        var received = await Task.WhenAll(
            WaitForMessageAsync(client1, message, TestContext.Current.CancellationToken),
            WaitForMessageAsync(client2, message, TestContext.Current.CancellationToken)
        );

        Assert.NotNull(received[0]);
        Assert.Null(received[1]);
    }

    [Fact]
    public async Task Client_Subscribed_To_Multiple_Keys_Receives_Messages_From_All()
    {
        var key = CreateKey();
        var otherKey = CreateKey();

        Assert.NotEqual(key, otherKey);

        await using var client = Fixture.CreateHubClient();
        await client.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client, key, TestContext.Current.CancellationToken);
        await JoinAsync(client, otherKey, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        var otherMessage = CreateAnotherMessage(otherKey);

        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);
        Assert.NotNull(
            await WaitForMessageAsync(client, message, TestContext.Current.CancellationToken)
        );

        await Fixture.BroadcastMessageAsync(otherMessage, TestContext.Current.CancellationToken);
        Assert.NotNull(
            await WaitForMessageAsync(client, otherMessage, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task Client_Leaving_One_Key_Remains_Subscribed_To_Other_Keys()
    {
        var key = CreateKey();
        var otherKey = CreateKey();

        Assert.NotEqual(key, otherKey);

        await using var client = Fixture.CreateHubClient();
        await client.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client, key, TestContext.Current.CancellationToken);
        await JoinAsync(client, otherKey, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);
        var otherMessage = CreateMessage(otherKey);

        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);
        Assert.NotNull(
            await WaitForMessageAsync(client, message, TestContext.Current.CancellationToken)
        );

        await Fixture.BroadcastMessageAsync(otherMessage, TestContext.Current.CancellationToken);
        Assert.NotNull(
            await WaitForMessageAsync(client, otherMessage, TestContext.Current.CancellationToken)
        );

        await LeaveAsync(client, otherKey, TestContext.Current.CancellationToken);

        var messageAfter = CreateAnotherMessage(key);
        var otherMessageAfter = CreateAnotherMessage(otherKey);

        await Fixture.BroadcastMessageAsync(messageAfter, TestContext.Current.CancellationToken);
        Assert.NotNull(
            await WaitForMessageAsync(client, messageAfter, TestContext.Current.CancellationToken)
        );

        await Fixture.BroadcastMessageAsync(
            otherMessageAfter,
            TestContext.Current.CancellationToken
        );
        Assert.Null(
            await WaitForMessageAsync(
                client,
                otherMessageAfter,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task Client_Leaving_An_Unsubscribed_Key_Does_Not_Affect_Existing_Subscriptions()
    {
        var key = CreateKey();
        var otherKey = CreateKey();

        Assert.NotEqual(key, otherKey);

        await using var client = Fixture.CreateHubClient();
        await client.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client, key, TestContext.Current.CancellationToken);
        await LeaveAsync(client, otherKey, TestContext.Current.CancellationToken);

        var message = CreateMessage(key);

        await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);
        Assert.NotNull(
            await WaitForMessageAsync(client, message, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task Messages_Are_Isolated_Between_Keys()
    {
        var key = CreateKey();
        var otherKey = CreateKey();

        Assert.NotEqual(key, otherKey);

        await using var client1 = Fixture.CreateHubClient();
        await using var client2 = Fixture.CreateHubClient();

        await client1.StartAsync(TestContext.Current.CancellationToken);
        await client2.StartAsync(TestContext.Current.CancellationToken);

        await JoinAsync(client1, key, TestContext.Current.CancellationToken);
        await JoinAsync(client2, otherKey, TestContext.Current.CancellationToken);

        TMessage[] messages = [CreateMessage(key), CreateAnotherMessage(key)];

        TMessage[] otherMessages = [CreateMessage(otherKey), CreateAnotherMessage(otherKey)];

        foreach (var message in messages.Interleave(otherMessages))
        {
            await Fixture.BroadcastMessageAsync(message, TestContext.Current.CancellationToken);
        }

        foreach (var message in messages)
        {
            var received = await WaitForMessageAsync(
                client1,
                message,
                TestContext.Current.CancellationToken
            );

            Assert.NotNull(received);
            Assert.Empty(received.Prefix);
        }

        foreach (var message in otherMessages)
        {
            var received = await WaitForMessageAsync(
                client2,
                message,
                TestContext.Current.CancellationToken
            );

            Assert.NotNull(received);
            Assert.Empty(received.Prefix);
        }
    }
}
