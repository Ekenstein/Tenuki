using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Services.Logic.Game;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameStateGenerators
{
    public static Gen<GameState> Empty =>
        from id in GameIdGenerators.Any
        from gameSettings in GameSettingsGenerators.Valid
        let now = DateTimeOffset.UnixEpoch
        select GameLogic.CreateGame(id, gameSettings, now).AssertNoFailure();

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

    public static Arbitrary<GameState> ReachableArbitrary => Arb.From(Reachable, ShrinkReachable);

    private static IEnumerable<GameState> ShrinkReachable(GameState state)
    {
        var points = state
            .History.OfType<BoardEvent.Stone>()
            .Select(stone => stone.Point)
            .ToArray();

        var now = DateTimeOffset.UnixEpoch;

        var initialState = GameLogic.CreateGame(state.Id, state.Settings, now).AssertNoFailure();

        // Shrink the move history.
        foreach (var shrunkPoints in ShrinkPoints(points, initialState.Settings))
        {
            yield return PlayMoves(initialState, shrunkPoints, now);
        }

        // Shrink the game settings.
        foreach (var settings in GameSettingsGenerators.ValidArbitrary.Shrinker(state.Settings))
        {
            var shrunkInitialState = GameLogic
                .CreateGame(state.Id, settings, now)
                .AssertNoFailure();

            yield return PlayMoves(shrunkInitialState, points, now);
        }
    }

    private static IEnumerable<Point[]> ShrinkPoints(Point[] points, GameSettings settings) =>
        Arb.Array(Arb.From(PointGenerators.Reachable(settings))).Shrinker(points);
}
