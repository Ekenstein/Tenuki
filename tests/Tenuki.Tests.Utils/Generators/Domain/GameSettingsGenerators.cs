using System.Collections.Immutable;
using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameSettingsGenerators
{
    private static readonly ImmutableArray<int> NoHandicaps = [0];

    private static readonly ImmutableArray<int> LimitedHandicaps = [0, 2, 3, 4];

    private static readonly ImmutableArray<int> StandardHandicaps = [0, 2, 3, 4, 5, 6, 7, 8, 9];

    private static Gen<int> BoardSizeGen => Gen.Choose(1, 19);

    private static Gen<int> ValidHandicapGen(int boardSize) =>
        Gen.Elements(ValidHandicaps(boardSize).ToArray());

    private static ImmutableArray<int> ValidHandicaps(int boardSize) =>
        boardSize switch
        {
            < 7 => NoHandicaps,
            7 => LimitedHandicaps,
            _ when boardSize % 2 == 0 => LimitedHandicaps,
            _ => StandardHandicaps,
        };

    public static Gen<GameSettings> Valid =>
        from boardSize in BoardSizeGen
        from komi in ArbMap.Default.GeneratorFor<double>()
        from handicap in ValidHandicapGen(boardSize)
        from timeSettings in TimeSettingsGenerators.Any
        select new GameSettings(boardSize, komi, handicap, timeSettings);
}
