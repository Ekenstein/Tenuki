using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Services.Tests.Generators;

internal static class SuicideScenarioGenerators
{
    public static Gen<SuicideScenario> Any =>
        from color in Gen.Elements(Enum.GetValues<PlayerColor>())
        let settings = GameSettings.Default
        from x in Gen.Choose(0, settings.BoardSize - 1)
        from y in Gen.Choose(0, settings.BoardSize - 1)
        let centerPoint = new Point(x, y)
        let surroundingStones = centerPoint
            .GetAdjacentPoints(settings)
            .Select(point => point.ToStone(color))
        let boardPosition = BoardPosition.Empty.AddStones(surroundingStones)
        select new SuicideScenario(boardPosition, centerPoint.ToStone(color.Opponent), settings);

    public static Arbitrary<SuicideScenario> Arbitrary => Arb.From(Any);
}
