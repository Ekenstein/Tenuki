using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Tenuki.Commons;
using Tenuki.Server.Json;
using Tenuki.Server.Redis;
using Tenuki.Server.Tests.Fixtures;
using Tenuki.Services.Application.Game;
using Tenuki.Services.Logic.Game;
using Tenuki.Tests.Utils;
using Xunit;

namespace Tenuki.Server.Tests.Redis;

public sealed class RedisGameStateStoreTests(RedisFixture fixture) : IClassFixture<RedisFixture>
{
    private static readonly IOptions<JsonOptions> JsonOptions =
        Microsoft.Extensions.Options.Options.Create(
            new JsonOptions().Apply(x => JsonUtils.ConfigureOptions(x.SerializerOptions))
        );

    private static GameEntry CreateGameEntry() =>
        new(
            GameLogic.CreateGame(GameId.NewId(), GameSettings.Default, new()).AssertNoFailure(),
            new(SecretToken.Generate().ComputeHash(), SecretToken.Generate().ComputeHash())
        );

    private readonly RedisGameStore Instance = new(
        fixture.Connection,
        RedisStreamSettings.Default,
        JsonOptions
    );

    [Fact]
    public async Task GetAsync_Returns_Null_If_Game_Does_Not_Exist()
    {
        var result = await Instance.GetAsync(GameId.NewId(), TestContext.Current.CancellationToken);
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_Returns_Created_Game()
    {
        var expectedGame = CreateGameEntry();
        await SeedGameAsync(expectedGame);
        var actualGame = await Instance.GetAsync(
            expectedGame.State.Id,
            TestContext.Current.CancellationToken
        );
        Assert.NotNull(actualGame);
        Assert.Equivalent(expectedGame, actualGame, strict: true);
    }

    [Fact]
    public async Task UpdateAsync_Returns_False_If_Game_Does_Not_Exist()
    {
        var result = await Instance.UpdateAsync(
            CreateGameEntry(),
            1,
            [],
            TestContext.Current.CancellationToken
        );
        Assert.False(result);
    }

    [Fact]
    public async Task UpdateAsync_Returns_True_If_Game_Has_Expected_Revision()
    {
        var game = CreateGameEntry();

        await SeedGameAsync(game);
        var result = await Instance.UpdateAsync(
            game,
            game.State.Revision,
            [],
            TestContext.Current.CancellationToken
        );
        Assert.True(result);
    }

    [Fact]
    public async Task UpdateAsync_Returns_False_If_Game_Does_Not_Have_Expected_Revision()
    {
        var game = CreateGameEntry();
        await SeedGameAsync(game);
        var result = await Instance.UpdateAsync(
            game,
            game.State.Revision - 1,
            [],
            TestContext.Current.CancellationToken
        );
        Assert.False(result);
    }

    private async Task SeedGameAsync(GameEntry game)
    {
        var db = fixture.Connection.GetDatabase();

        await db.HashSetAsync(
                RedisConstants.GameKey(game.State.Id),
                game.ToHashEntries(fixture.JsonOptions)
            )
            .WaitAsync(TestContext.Current.CancellationToken);
    }
}
