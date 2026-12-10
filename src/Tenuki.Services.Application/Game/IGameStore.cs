using System.Collections.Immutable;
using Tenuki.Commons;
using Tenuki.Protocol;

namespace Tenuki.Services.Application.Game;

public interface IGameStore
{
    /// <summary>
    /// Atomically commits a new game state if the expected revision matches.
    /// A successful commit also schedules a state change notification.
    /// </summary>
    Task<bool> UpdateAsync(
        GameEntry game,
        long expectedRevision,
        ImmutableList<GameCommand> committedCommands,
        CancellationToken cancellationToken
    );

    Task<GameEntry?> GetAsync(GameId gameId, CancellationToken cancellationToken);
}
