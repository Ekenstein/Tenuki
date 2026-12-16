using Tenuki.Commons;

namespace Tenuki.Services.Application.GameLobby;

internal static class GameLobbyEntry
{
    public static GameLobbyEntry<TState> Create<TState>(TState state, GameLobbyOwnership ownership)
        where TState : GameLobbyState => new(state, ownership);
}

public sealed record GameLobbyEntry<TState>(TState State, GameLobbyOwnership Ownership)
    where TState : GameLobbyState
{
    public GameLobbyEntry<U> Select<U>(Func<TState, U> selector)
        where U : GameLobbyState => GameLobbyEntry.Create(selector(State), Ownership);
};
