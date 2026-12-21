using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameLobbySettingsGenerators
{
    public static Gen<GameLobbySettings> Valid =>
        from gameSettings in GameSettingsGenerators.Valid
        from colorPreference in ColorPreferenceGenerators.Any
        select new GameLobbySettings(gameSettings, colorPreference);
}
