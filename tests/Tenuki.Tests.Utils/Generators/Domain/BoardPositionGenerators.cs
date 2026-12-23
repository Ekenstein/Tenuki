using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class BoardPositionGenerators
{
    public static Gen<BoardPosition> Empty => Gen.Constant(BoardPosition.Empty);

    public static Gen<BoardPosition> Reachable(GameSettings gameSettings) =>
        from initial in Empty
        from moveCount in Gen.Choose(0, 30)
        from stones in Gen.ListOf(StoneGenerators.Reachable(gameSettings), moveCount)
        select PlaceStone(initial, stones, gameSettings);

    private static BoardPosition PlaceStone(
        BoardPosition position,
        IEnumerable<Stone> stones,
        GameSettings gameSettings
    ) => stones.Aggregate(position, (position, stone) =>
        {
            return position.PlaceStone(stone, gameSettings) switch
            {
                Success<BoardPosition> success => success.Value,
                _ => position,
            };
        });
}
