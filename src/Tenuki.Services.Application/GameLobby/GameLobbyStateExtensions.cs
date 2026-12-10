using Tenuki.Commons;

namespace Tenuki.Services.Application.GameLobby;

internal static class GameLobbyStateExtensions
{
    extension(GameLobbyState state)
    {
        internal GameLobbyDescription ToDescription()
        {
            return new GameLobbyDescription(
                state.GameId,
                state.Revision,
                state.Settings,
                state switch
                {
                    GameLobbyState.Waiting => GameLobbyStatus.Waiting,
                    GameLobbyState.Started => GameLobbyStatus.Started,
                }
            );
        }
    }
}
