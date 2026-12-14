using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameLobbyDescriptionGenerators
{
    public static Gen<GameLobbyDescription> Any =>
        from id in GameIdGenerators.Any
        from revision in Gen.Choose(0, 1000)
        from settings in GameLobbySettingsGenerators.Valid
        from status in GameLobbyStatusGenerators.Any
        select new GameLobbyDescription(id, revision, settings, status);
}
