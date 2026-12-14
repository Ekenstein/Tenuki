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

    private static Gen<TimeSettings.Fixed> FixedTimeSettingsGen =>
        from mainTime in Gen.Choose(0, 3600)
        select new TimeSettings.Fixed(mainTime);

    private static Gen<TimeSettings.ByoYomi> ByoYomiTimeSettingsGen =>
        from fixedTime in FixedTimeSettingsGen
        from byoYomiPeriods in Gen.Choose(1, 10)
        from byoYomiTime in Gen.Choose(1, 60)
        select new TimeSettings.ByoYomi(fixedTime.MainTimeMs, byoYomiPeriods, byoYomiTime);

    private static Gen<TimeSettings> TimeSettingsGen =>
        Gen.OneOf(
            FixedTimeSettingsGen.Select(x => (TimeSettings)x),
            ByoYomiTimeSettingsGen.Select(x => (TimeSettings)x)
        );

    public static Gen<GameSettings> Valid =>
        from boardSize in BoardSizeGen
        from komi in ArbMap.Default.GeneratorFor<double>()
        from handicap in ValidHandicapGen(boardSize)
        from timeSettings in TimeSettingsGen
        select new GameSettings(boardSize, komi, handicap, timeSettings);
}
