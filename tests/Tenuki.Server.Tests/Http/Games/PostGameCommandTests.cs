using System.Net;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Server.Http.Models;
using Tenuki.Server.Tests.Fixtures;
using Tenuki.Tests.Utils;
using Xunit;

namespace Tenuki.Server.Tests.Http.Games;

public sealed class PostGameCommandTests(ServerFixture fixture) : IClassFixture<ServerFixture>
{
    [Fact]
    public async Task PostGameCommand_Without_Token_Returns_401_Unauthorized()
    {
        var request = new PostGameCommandRequest(
            1,
            new GameCommand.Pass(CommandId.NewId(), PlayerColor.Black)
        );
        using var response = await fixture.Games.PostGameCommandAsync(
            GameId.NewId(),
            request,
            null,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostGameCommand_With_Invalid_Token_Returns_401_Unauthorized()
    {
        var request = new PostGameCommandRequest(
            1,
            new GameCommand.Pass(CommandId.NewId(), PlayerColor.Black)
        );
        using var response = await fixture.Games.PostGameCommandAsync(
            GameId.NewId(),
            request,
            "Hello World",
            TestContext.Current.CancellationToken
        );
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory, InlineData(PlayerColor.Black), InlineData(PlayerColor.White)]
    public async Task PostGameCommand_With_Token_Not_Belong_To_Color_Returns_403_Forbidden(
        PlayerColor color
    )
    {
        var game = await fixture
            .CreateGameAsync(GameLobbySettings.Default, TestContext.Current.CancellationToken)
            .AssertNoFailureAsync(TestContext.Current.CancellationToken);
        var request = new PostGameCommandRequest(1, new GameCommand.Pass(CommandId.NewId(), color));

        var token = color switch
        {
            PlayerColor.Black => game.WhiteToken,
            PlayerColor.White => game.BlackToken,
        };

        using var response = await fixture.Games.PostGameCommandAsync(
            game.State.Id,
            request,
            token,
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostGameCommand_For_Non_Existing_Game_Returns_404_NotFound()
    {
        var request = new PostGameCommandRequest(
            1,
            new GameCommand.Pass(CommandId.NewId(), PlayerColor.Black)
        );
        var token = SecretToken.Generate().ToHexString();
        using var response = await fixture.Games.PostGameCommandAsync(
            GameId.NewId(),
            request,
            token,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostGameCommand_With_Revision_Mismatch_Returns_409_Conflict()
    {
        var game = await fixture
            .CreateGameAsync(GameLobbySettings.Default, TestContext.Current.CancellationToken)
            .AssertNoFailureAsync(TestContext.Current.CancellationToken);

        var request = new PostGameCommandRequest(
            game.State.Revision + 1,
            new GameCommand.Pass(CommandId.NewId(), PlayerColor.Black)
        );
        using var response = await fixture.Games.PostGameCommandAsync(
            game.State.Id,
            request,
            game.BlackToken,
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.IsType<GameCommandConflictResponse.RevisionMismatch>(
            await response.Content.AssertJsonContentAsync<GameCommandConflictResponse>(
                fixture.JsonOptions,
                TestContext.Current.CancellationToken
            )
        );
    }
}
