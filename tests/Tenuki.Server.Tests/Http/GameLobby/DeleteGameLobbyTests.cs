using System.Net;
using Tenuki.Commons;
using Tenuki.Server.Tests.Fixtures;
using Tenuki.Services.Application.GameLobby;
using Tenuki.Tests.Utils;
using Xunit;

namespace Tenuki.Server.Tests.Http.GameLobby;

public sealed class DeleteGameLobbyTests(ServerFixture fixture) : IClassFixture<ServerFixture>
{
    [Fact]
    public async Task Delete_Non_Existing_Game_Results_In_404_NotFound()
    {
        var ownerToken = SecretToken.Generate().ComputeHash().ToHexString();
        using var response = await fixture.GameLobbies.DeleteGameLobbyAsync(
            GameId.NewId(),
            ownerToken,
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Existing_Game_Without_OwnerToken_Results_In_401_Unauthorized()
    {
        var (_, gameLobby) = await CreateGameLobbyAsync();
        using var response = await fixture.GameLobbies.DeleteGameLobbyAsync(
            gameLobby.GameId,
            null,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var actualGameLobby = await fixture.GetGameLobbyAsync(
            gameLobby.GameId,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(gameLobby, actualGameLobby);
    }

    [Fact]
    public async Task Delete_Existing_Game_With_Invalid_OwnerToken_Results_In_401_Unauthorized()
    {
        var (_, gameLobby) = await CreateGameLobbyAsync();

        using var response = await fixture.GameLobbies.DeleteGameLobbyAsync(
            gameLobby.GameId,
            "Hello World",
            TestContext.Current.CancellationToken
        );
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var actualGameLobby = await fixture.GetGameLobbyAsync(
            gameLobby.GameId,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(gameLobby, actualGameLobby);
    }

    [Fact]
    public async Task Delete_Existing_Game_With_Token_Not_Representing_The_Owner_Results_In_403_Forbidden()
    {
        var (_, gameLobby) = await CreateGameLobbyAsync();
        var token = SecretToken.Generate().ComputeHash().ToHexString();

        using var response = await fixture.GameLobbies.DeleteGameLobbyAsync(
            gameLobby.GameId,
            token,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var actualGameLobby = await fixture.GetGameLobbyAsync(
            gameLobby.GameId,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(gameLobby, actualGameLobby);
    }

    [Fact]
    public async Task Delete_Started_Game_Results_In_400_BadRequest()
    {
        var game = await fixture
            .CreateGameAsync(GameLobbySettings.Default, TestContext.Current.CancellationToken)
            .AssertNoFailureAsync(TestContext.Current.CancellationToken);

        var expectedGameLobby = await fixture.GetGameLobbyAsync(
            game.State.Id,
            TestContext.Current.CancellationToken
        );

        using var response = await fixture.GameLobbies.DeleteGameLobbyAsync(
            game.State.Id,
            game.OwnerToken,
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await response.GetErrorsAsync(
            fixture.JsonOptions,
            TestContext.Current.CancellationToken
        );
        Assert.Contains(GameLobbyServiceErrors.CanNotRemoveStartedGame, errors);

        var actualGameLobby = await fixture.GetGameLobbyAsync(
            game.State.Id,
            TestContext.Current.CancellationToken
        );
        Assert.Equal(expectedGameLobby, actualGameLobby);
    }

    private async Task<(string ownerToken, GameLobbyState gameLobby)> CreateGameLobbyAsync()
    {
        var gameLobby = await fixture
            .PostGameLobbyAsync(GameLobbySettings.Default, TestContext.Current.CancellationToken)
            .AssertNoFailureAsync(TestContext.Current.CancellationToken);
        var expectedGameLobby = await fixture.GetGameLobbyAsync(
            gameLobby.Id,
            TestContext.Current.CancellationToken
        );
        return (gameLobby.OwnerToken, expectedGameLobby);
    }
}
