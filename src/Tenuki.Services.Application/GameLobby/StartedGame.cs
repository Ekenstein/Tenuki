using Tenuki.Commons;
using Tenuki.Services.Application.Game;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Services.Application.GameLobby;

public sealed class StartedGame
{
    public GameLobbyEntry<GameLobbyState.Started> Lobby { get; }
    public GameEntry Game { get; }

    private StartedGame(GameLobbyEntry<GameLobbyState.Started> lobby, GameEntry game)
    {
        Lobby = lobby;
        Game = game;
    }

    internal static Result<StartedGame> Create(
        GameLobbyEntry<GameLobbyState.Started> lobby,
        DateTimeOffset now
    )
    {
        if (
            !lobby.Ownership.Challengers.TryGetValue(
                lobby.State.AcceptedChallengeId,
                out var challengerTokenHash
            )
        )
        {
            throw new InvalidOperationException(
                $"Missing ownership for challenge '{lobby.State.AcceptedChallengeId}'"
            );
        }

        var updatedLobby = lobby with { Ownership = lobby.Ownership.ClearChallengers() };

        var ownership = CreateGameOwnership(
            lobby.State.OwnerColor,
            lobby.Ownership.Owner,
            challengerTokenHash
        );

        return from gameState in GameLogic.CreateGame(
                lobby.State.GameId,
                lobby.State.Settings.GameSettings,
                now
            )
            let game = new GameEntry(gameState, ownership)
            select new StartedGame(updatedLobby, game);
    }

    private static GameOwnership CreateGameOwnership(
        PlayerColor ownerColor,
        SecretTokenHash ownerTokenHash,
        SecretTokenHash challengerTokenHash
    ) =>
        ownerColor switch
        {
            PlayerColor.Black => new(ownerTokenHash, challengerTokenHash),
            PlayerColor.White => new(challengerTokenHash, ownerTokenHash),
            _ => throw new ArgumentOutOfRangeException(
                nameof(ownerColor),
                $"Could not recognize the owner color '{ownerColor}'"
            ),
        };
}
