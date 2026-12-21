using System.Runtime.CompilerServices;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Services.Application.Game;

public sealed class GameService(IGameStore store, IGamePresence presence, TimeProvider timeProvider)
{
    public async Task<GameState?> GetGameAsync(GameId gameId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var gameEntry = await store.GetAsync(gameId, cancellationToken);
        return gameEntry?.State;
    }

    public async IAsyncEnumerable<GameDescription> GetLiveGamesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        await foreach (var gameId in presence.GetLiveGamesAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var game = await store.GetAsync(gameId, cancellationToken);
            if (game is not null)
            {
                yield return new(game.State.Id, game.State.Settings, game.State.Revision);
            }
        }
    }

    public async Task<GameCommandResponse> ApplyGameCommandAsync(
        GameId gameId,
        long expectedRevision,
        GameCommand command,
        SecretToken token,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var game = await store.GetAsync(gameId, cancellationToken);
        if (game is null)
        {
            return new GameCommandResponse.NotFound(gameId);
        }

        var tokenHash = command.Color switch
        {
            PlayerColor.Black => game.Ownership.Black,
            PlayerColor.White => game.Ownership.White,
        };

        if (!token.Verify(tokenHash))
        {
            return new GameCommandResponse.Forbidden();
        }

        var commandOutcome = GameLogic.ApplyGameCommand(
            game.State,
            command,
            timeProvider.GetUtcNow()
        );

        var updatedGame = game with { State = commandOutcome.State };

        var updateResult = await store.UpdateAsync(
            game: updatedGame,
            expectedRevision: expectedRevision,
            committedCommands: commandOutcome is GameCommandOutcome.Applied ? [command] : [],
            cancellationToken: cancellationToken
        );

        if (!updateResult)
        {
            return new GameCommandResponse.RevisionMismatch();
        }

        return commandOutcome switch
        {
            GameCommandOutcome.Applied applied => new GameCommandResponse.Applied(
                applied.State.Revision
            ),
            GameCommandOutcome.Rejected rejected => new GameCommandResponse.Rejected(
                rejected.Errors
            ),
            GameCommandOutcome.TimeExpired timeExpired => new GameCommandResponse.TimeExpired(
                timeExpired.State.Revision
            ),
        };
    }
}
