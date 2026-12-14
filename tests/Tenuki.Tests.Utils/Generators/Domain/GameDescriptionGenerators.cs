using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameDescriptionGenerators
{
    public static Gen<GameDescription> Any =>
        from id in GameIdGenerators.Any
        from settings in GameSettingsGenerators.Valid
        from revision in Gen.Choose(1, 1000)
        select new GameDescription(id, settings, revision);
}
