using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Server.Tests.Clients;
using Tenuki.Server.Tests.Fixtures;

namespace Tenuki.Server.Tests.SignalR;

public sealed class GameLobbySubscriptionTests(ServerFixture fixture)
    : KeyedSubscriptionContractTests<GameId, GameLobbyMessage>(fixture)
{
    protected override GameLobbyMessage CreateAnotherMessage(GameId key) =>
        new GameLobbyMessage.StateUpdated(
            key,
            1,
            new GameLobbyState.Waiting(key, GameLobbySettings.Default, [], 1)
        );

    protected override GameId CreateKey() => GameId.NewId();

    protected override GameLobbyMessage CreateMessage(GameId key) =>
        new GameLobbyMessage.StateUpdated(
            key,
            2,
            new GameLobbyState.Waiting(key, GameLobbySettings.Default, [], 2)
        );

    protected override Task JoinAsync(
        TenukiClient client,
        GameId key,
        CancellationToken cancellationToken
    ) => client.JoinGameLobbyAsync(key, cancellationToken);

    protected override Task LeaveAsync(
        TenukiClient client,
        GameId key,
        CancellationToken cancellationToken
    ) => client.LeaveGameLobbyAsync(key, cancellationToken);

    protected override Task<ReceivedMessage<
        GameLobbyMessage,
        GameLobbyMessage
    >?> WaitForAnyMessageAsync(TenukiClient client, CancellationToken cancellationToken) =>
        client.GameLobbyMessages.WaitForMessageAsync(TimeSpan.FromSeconds(1), cancellationToken);

    protected override Task<ReceivedMessage<
        GameLobbyMessage,
        GameLobbyMessage
    >?> WaitForMessageAsync(
        TenukiClient client,
        GameLobbyMessage message,
        CancellationToken cancellationToken
    ) =>
        client.GameLobbyMessages.WaitForMessageAsync<GameLobbyMessage>(
            x => x == message,
            TimeSpan.FromSeconds(1),
            cancellationToken
        );
}
