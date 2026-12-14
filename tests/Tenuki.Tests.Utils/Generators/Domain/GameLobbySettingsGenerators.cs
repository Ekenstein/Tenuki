using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameLobbySettingsGenerators
{
    private static Gen<ColorPreference> ColorPreferenceGen =>
        Gen.Elements(Enum.GetValues<ColorPreference>());

    public static Gen<GameLobbySettings> Valid =>
        from gameSettings in GameSettingsGenerators.Valid
        from colorPreference in ColorPreferenceGen
        select new GameLobbySettings(gameSettings, colorPreference);
}
