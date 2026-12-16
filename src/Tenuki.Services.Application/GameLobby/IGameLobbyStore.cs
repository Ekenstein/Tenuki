using Tenuki.Commons;

namespace Tenuki.Services.Application.GameLobby;

public interface IGameLobbyStore
{
    Task<GameLobbyEntry<GameLobbyState>?> GetAsync(
        GameId gameId,
        CancellationToken cancellationToken
    );
    Task<bool> CreateAsync(
        GameLobbyEntry<GameLobbyState.Waiting> lobby,
        CancellationToken cancellationToken
    );
    Task<bool> RemoveAsync(
        GameId gameId,
        long expectedRevision,
        CancellationToken cancellationToken
    );
    Task<bool> UpdateAsync(
        GameLobbyEntry<GameLobbyState.Waiting> lobby,
        long expectedRevision,
        CancellationToken cancellationToken
    );
    Task<bool> StartAsync(
        StartedGame startedGame,
        long expectedRevision,
        CancellationToken cancellationToken
    );
}
