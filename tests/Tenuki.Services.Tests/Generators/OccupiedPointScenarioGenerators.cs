using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Tests.Utils.Generators.Domain;

namespace Tenuki.Services.Tests.Generators;

internal static class OccupiedPointScenarioGenerators
{
    public static Gen<OccupiedPointScenario> Any =>
        from gameSettings in GameSettingsGenerators.Valid
        from position in BoardPositionGenerators.Reachable(gameSettings)
        let stones = position.Position.Select(x => new Stone(x.Color, x.Point)).ToArray()
        where stones.Length > 0
        from placedStone in Gen.Elements(stones)
        select new OccupiedPointScenario(position, placedStone, gameSettings);

    public static Arbitrary<OccupiedPointScenario> Arbitrary => Arb.From(Any);
}
