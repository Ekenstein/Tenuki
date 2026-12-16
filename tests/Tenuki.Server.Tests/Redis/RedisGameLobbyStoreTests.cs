using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Tenuki.Commons;
using Tenuki.Server.Json;
using Tenuki.Server.Redis;
using Tenuki.Server.Tests.Fixtures;
using Tenuki.Services.Application.GameLobby;
using Tenuki.Services.Logic.GameLobby;
using Tenuki.Tests.Utils;
using Xunit;

namespace Tenuki.Server.Tests.Redis;

public sealed class RedisGameLobbyStoreTests(RedisFixture fixture) : IClassFixture<RedisFixture>
{
    private static readonly IOptions<JsonOptions> JsonOptions =
        Microsoft.Extensions.Options.Options.Create(
            new JsonOptions().Apply(x => JsonUtils.ConfigureOptions(x.SerializerOptions))
        );

    private static GameLobbyEntry<GameLobbyState.Started> CreateStartedGameLobbyEntry(
        GameLobbyEntry<GameLobbyState.Waiting>? waiting = null
    )
    {
        waiting ??= CreateWaitingGameLobbyEntry();
        var challengeId = ChallengeId.NewId();
        return waiting.Select(state =>
        {
            return new GameLobbyState.Started(
                state.GameId,
                state.Settings,
                challengeId,
                PlayerColor.Black,
                state.Revision + 1
            );
        }) with
        {
            Ownership = waiting.Ownership.AddChallenger(challengeId, SecretToken.Generate()),
        };
    }

    private static GameLobbyEntry<GameLobbyState.Waiting> CreateWaitingGameLobbyEntry(
        GameId? gameId = null
    ) =>
        new(
            GameLobbyLogic
                .CreateLobby(gameId ?? GameId.NewId(), GameLobbySettings.Default)
                .AssertNoFailure(),
            new(SecretToken.Generate().ComputeHash(), [])
        );

    private readonly RedisGameLobbyStore Instance = new(
        fixture.Connection,
        RedisStreamSettings.Default,
        JsonOptions
    );

    [Fact]
    public async Task CreateAsync_Returns_False_If_GameLobby_With_Id_Exists()
    {
        var lobby = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(lobby, TestContext.Current.CancellationToken));
        Assert.False(
            await Instance.CreateAsync(
                CreateWaitingGameLobbyEntry(lobby.State.GameId),
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task GetAsync_Returns_Null_If_GameLobby_Does_Not_Exist()
    {
        var result = await Instance.GetAsync(GameId.NewId(), TestContext.Current.CancellationToken);
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_Returns_Existing_GameLobby()
    {
        var expected = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(expected, TestContext.Current.CancellationToken));
        var actual = await Instance.GetAsync(
            expected.State.GameId,
            TestContext.Current.CancellationToken
        );
        Assert.NotNull(actual);
        Assert.Equivalent(expected, actual, strict: true);
    }

    [Fact]
    public async Task RemoveAsync_Returns_False_If_Game_Does_Not_Exist()
    {
        Assert.False(
            await Instance.RemoveAsync(GameId.NewId(), 0, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task RemoveAsync_Returns_False_If_Revision_Does_Not_Match()
    {
        var entry = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(entry, TestContext.Current.CancellationToken));
        Assert.False(
            await Instance.RemoveAsync(
                entry.State.GameId,
                entry.State.Revision + 1,
                TestContext.Current.CancellationToken
            )
        );
        Assert.NotNull(
            await Instance.GetAsync(entry.State.GameId, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task RemoveAsync_Returns_True_If_Revision_Match()
    {
        var entry = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(entry, TestContext.Current.CancellationToken));
        Assert.True(
            await Instance.RemoveAsync(
                entry.State.GameId,
                entry.State.Revision,
                TestContext.Current.CancellationToken
            )
        );
        Assert.Null(
            await Instance.GetAsync(entry.State.GameId, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task UpdateAsync_Returns_False_If_Game_Does_Not_Exist()
    {
        Assert.False(
            await Instance.UpdateAsync(
                CreateWaitingGameLobbyEntry(),
                0,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task UpdateAsync_Returns_False_If_Revision_Does_Not_Match()
    {
        var entry = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(entry, TestContext.Current.CancellationToken));
        Assert.False(
            await Instance.UpdateAsync(
                entry,
                entry.State.Revision + 1,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task UpdateAsync_Returns_True_If_Revision_Match()
    {
        var entry = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(entry, TestContext.Current.CancellationToken));

        var updatedEntry = entry with
        {
            State = entry.State with { Revision = entry.State.Revision + 1 },
            Ownership = entry.Ownership.AddChallenger(ChallengeId.NewId(), SecretToken.Generate()),
        };

        Assert.True(
            await Instance.UpdateAsync(
                updatedEntry,
                entry.State.Revision,
                TestContext.Current.CancellationToken
            )
        );

        var actual = await Instance.GetAsync(
            entry.State.GameId,
            TestContext.Current.CancellationToken
        );
        Assert.Equivalent(updatedEntry, actual, strict: true);
    }

    [Fact]
    public async Task StartAsync_Returns_False_If_Game_Does_Not_Exist()
    {
        var lobby = CreateStartedGameLobbyEntry();
        var startedGame = StartedGame.Create(lobby, DateTimeOffset.UnixEpoch).AssertNoFailure();
        Assert.False(
            await Instance.StartAsync(
                startedGame,
                startedGame.Lobby.State.Revision,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task StartAsync_Returns_False_If_Revision_Does_Not_Match()
    {
        var waiting = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(waiting, TestContext.Current.CancellationToken));

        var startedLobby = CreateStartedGameLobbyEntry(waiting);
        var startedGame = StartedGame
            .Create(startedLobby, DateTimeOffset.UnixEpoch)
            .AssertNoFailure();
        Assert.False(
            await Instance.StartAsync(
                startedGame,
                waiting.State.Revision + 1,
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task StartAsync_Returns_True_If_Revision_Match()
    {
        var waiting = CreateWaitingGameLobbyEntry();
        Assert.True(await Instance.CreateAsync(waiting, TestContext.Current.CancellationToken));

        var startedLobby = CreateStartedGameLobbyEntry(waiting);
        var startedGame = StartedGame
            .Create(startedLobby, DateTimeOffset.UnixEpoch)
            .AssertNoFailure();
        Assert.True(
            await Instance.StartAsync(
                startedGame,
                waiting.State.Revision,
                TestContext.Current.CancellationToken
            )
        );

        var actual = await Instance.GetAsync(
            startedLobby.State.GameId,
            TestContext.Current.CancellationToken
        );
        Assert.NotNull(actual);

        var expected = startedLobby with { Ownership = startedLobby.Ownership.ClearChallengers() };

        Assert.Equivalent(expected, actual, strict: true);
    }
}
