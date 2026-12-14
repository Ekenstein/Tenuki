using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameStateGenerators
{
    public static Gen<GameState> Reachable =>
        from id in GameIdGenerators.Any
        from gameSettings in GameSettingsGenerators.Valid
        let now = DateTimeOffset.UnixEpoch
        let initialState = GameLogic.CreateGame(id, gameSettings, now).AssertNoFailure()
        from moveCount in Gen.Choose(0, 30)
        from points in Gen.ListOf(PointGenerators.Reachable(gameSettings), moveCount)
        select PlayMoves(initialState, points, now);

    private static GameState PlayMoves(
        GameState initial,
        IEnumerable<Point> points,
        DateTimeOffset now
    ) => points.Aggregate(initial, (state, point) =>
        {
            var command = new GameCommand.Stone(CommandId.NewId(), state.NextPlayer, point);
            return GameLogic.ApplyGameCommand(state, command, now) switch
            {
                GameCommandOutcome.Applied applied => applied.State,
                _ => state,
            };
        });
}
