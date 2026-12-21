using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Server.Tests.Clients;
using Tenuki.Server.Tests.Fixtures;

namespace Tenuki.Server.Tests.SignalR;

public sealed class GameSubscriptionTests(ServerFixture fixture)
    : KeyedSubscriptionContractTests<GameId, GameMessage>(fixture)
{
    protected override GameId CreateKey() => GameId.NewId();

    protected override GameMessage CreateMessage(GameId gameId) =>
        new GameMessage.CommandsCommitted(gameId, 1, 2, []);

    protected override GameMessage CreateAnotherMessage(GameId key) =>
        new GameMessage.CommandsCommitted(key, 2, 3, []);

    protected override Task JoinAsync(
        TenukiClient client,
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return client.JoinGameAsync(gameId, cancellationToken);
    }

    protected override Task LeaveAsync(
        TenukiClient client,
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return client.LeaveGameAsync(gameId, cancellationToken);
    }

    protected override Task<ReceivedMessage<GameMessage, GameMessage>?> WaitForMessageAsync(
        TenukiClient client,
        GameMessage message,
        CancellationToken cancellationToken
    )
    {
        return client.GameMessages.WaitForMessageAsync<GameMessage>(
            x => x == message,
            TimeSpan.FromSeconds(1),
            cancellationToken
        );
    }

    protected override Task<ReceivedMessage<GameMessage, GameMessage>?> WaitForAnyMessageAsync(
        TenukiClient client,
        CancellationToken cancellationToken
    ) => client.GameMessages.WaitForMessageAsync(TimeSpan.FromSeconds(1), cancellationToken);
}
