using System.Collections.Immutable;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Tests.Utils.Generators.Domain;

public sealed record InvalidGameSettings(GameSettings GameSettings, Error ExpectedError);

public static class GameSettingsGenerators
{
    private static readonly ImmutableArray<int> NoHandicaps = [0];

    private static readonly ImmutableArray<int> LimitedHandicaps = [0, 2, 3, 4];

    private static readonly ImmutableArray<int> StandardHandicaps = [0, 2, 3, 4, 5, 6, 7, 8, 9];

    private static Gen<int> BoardSizeGen => Gen.Choose(1, 19);

    private static Gen<int> ValidHandicapGen(int boardSize) =>
        Gen.Elements(ValidHandicaps(boardSize).ToArray());

    private static Gen<InvalidGameSettings> InvalidBoardSize =>
        from settings in Valid
        from boardSize in Gen.Choose(-100, 0)
        let invalidSettings = settings with
        {
            BoardSize = boardSize,
        }
        select new InvalidGameSettings(invalidSettings, GameLogicErrors.InvalidBoardSize);

    private static Gen<InvalidGameSettings> InvalidHandicap =>
        from settings in Valid
        from handicap in Gen.Elements(-10, 1, 10)
        let invalidSettings = settings with
        {
            Handicap = handicap,
        }
        select new InvalidGameSettings(invalidSettings, GameLogicErrors.InvalidHandicap);

    public static Gen<InvalidGameSettings> Invalid => Gen.OneOf(InvalidBoardSize, InvalidHandicap);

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
        from rules in GoRulesGenerators.Any
        from timeSettings in TimeSettingsGenerators.Any
        select new GameSettings(boardSize, komi, handicap, rules, timeSettings);

    public static Arbitrary<GameSettings> ValidArbitrary => Arb.From(Valid, ShrinkValid);
    public static Arbitrary<InvalidGameSettings> InvalidArbitrary => Arb.From(Invalid);

    private static IEnumerable<GameSettings> ShrinkValid(GameSettings gameSettings)
    {
        foreach (var boardSize in Enumerable.Range(1, gameSettings.BoardSize - 1))
        {
            if (ValidHandicaps(boardSize).Contains(gameSettings.Handicap))
            {
                yield return gameSettings with
                {
                    BoardSize = boardSize,
                };
            }
        }

        if (gameSettings.Komi != 0)
        {
            yield return gameSettings with
            {
                Komi = 0,
            };
        }

        foreach (var handicap in ValidHandicaps(gameSettings.BoardSize))
        {
            if (handicap < gameSettings.Handicap)
            {
                yield return gameSettings with
                {
                    Handicap = handicap,
                };
            }
        }

        foreach (
            var timeSettings in TimeSettingsGenerators.AnyArbitrary.Shrinker(
                gameSettings.TimeSettings
            )
        )
        {
            yield return gameSettings with
            {
                TimeSettings = timeSettings,
            };
        }
    }
}
