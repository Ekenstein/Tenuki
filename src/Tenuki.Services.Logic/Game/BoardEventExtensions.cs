using Tenuki.Commons;

namespace Tenuki.Services.Logic.Game;

internal static class BoardEventExtensions
{
    internal static Result<(BoardPosition Current, BoardPosition? Previous)> Replay(
        this IEnumerable<BoardEvent> events,
        GameSettings gameSettings
    )
    {
        var initial = Result.Success<(BoardPosition Current, BoardPosition? Previous)>(
            (gameSettings.InitialBoardPosition, null)
        );

        return events.Aggregate(initial, (result, evt) =>
            from positions in result
            from current in evt switch
            {
                BoardEvent.Stone stone => positions.Current.PlaceStone(
                    new(stone.Color, stone.Point),
                    gameSettings
                ),
                BoardEvent.Pass => Result.Success(positions.Current),
            }
            select (Current: current, Previous: positions.Current)
        );
    }
}
