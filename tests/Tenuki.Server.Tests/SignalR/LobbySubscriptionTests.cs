using Tenuki.Protocol;
using Tenuki.Server.Tests.Clients;
using Tenuki.Server.Tests.Fixtures;

namespace Tenuki.Server.Tests.SignalR;

public readonly struct Unit;

public sealed class LobbySubscriptionTests(ServerFixture fixture)
    : SubscriptionContractTests<Unit, LobbyMessage>(fixture)
{
    protected override Unit CreateKey() => default;

    protected override Task JoinAsync(
        TenukiClient client,
        Unit key,
        CancellationToken cancellationToken
    ) => client.JoinLobbyAsync(cancellationToken);

    protected override Task LeaveAsync(
        TenukiClient client,
        Unit key,
        CancellationToken cancellationToken
    ) => client.LeaveLobbyAsync(cancellationToken);

    protected override LobbyMessage CreateMessage(Unit key) =>
        new LobbyMessage.GameLobbiesAdded([]);

    protected override LobbyMessage CreateAnotherMessage(Unit key) =>
        new LobbyMessage.GameLobbiesRemoved([]);

    protected override Task<ReceivedMessage<LobbyMessage, LobbyMessage>?> WaitForMessageAsync(
        TenukiClient client,
        LobbyMessage message,
        CancellationToken cancellationToken
    ) =>
        client.LobbyMessages.WaitForMessageAsync<LobbyMessage>(
            x => x == message,
            TimeSpan.FromSeconds(1),
            cancellationToken
        );

    protected override Task<ReceivedMessage<LobbyMessage, LobbyMessage>?> WaitForAnyMessageAsync(
        TenukiClient client,
        CancellationToken cancellationToken
    ) => client.LobbyMessages.WaitForMessageAsync(TimeSpan.FromSeconds(1), cancellationToken);
}
