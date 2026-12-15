using Tenuki.Commons;

namespace Tenuki.Server.Extensions;

internal static class GameLobbyStateExtensions
{
    extension(GameLobbyState state)
    {
        public GameLobbyStatus Status =>
            state switch
            {
                GameLobbyState.Waiting => GameLobbyStatus.Waiting,
                GameLobbyState.Started => GameLobbyStatus.Started,
            };

        public GameLobbyDescription ToDescription() =>
            new(state.GameId, state.Revision, state.Settings, state.Status);
    }
}
