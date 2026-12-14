namespace Tenuki.Services.Application.GameLobby;

internal static class GameLobbyServiceErrors
{
    public static readonly Error ChallengerNotFound = new(
        nameof(ChallengerNotFound),
        "The challenger of the challenge could not be found."
    );

    public static readonly Error CanNotRemoveStartedGame = new(
        nameof(CanNotRemoveStartedGame),
        "The game lobby can not be removed because the game has already started."
    );
}
