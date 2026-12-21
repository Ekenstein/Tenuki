using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Services.Logic.Game;
using Tenuki.Tests.Utils;
using Tenuki.Tests.Utils.Generators.Domain;
using Xunit;

namespace Tenuki.Services.Tests.Generators;

internal static class KoScenarioGenerators
{
    private static readonly Point[] KoMoves =
    [
        new(0, 1), // Black
        new(2, 0), // White
        new(1, 0), // Black
        new(3, 1), // White
        new(1, 2), // Black
        new(2, 2), // White
        new(2, 1), // Black
        new(1, 1), // White captures
    ];

    public static Gen<KoScenario> Any =>
        from initialState in GameStateGenerators.Empty

        let size = initialState.Settings.BoardSize

        where size >= 5 && initialState.Settings.Handicap == 0
        from x in Gen.Choose(0, size - 4)
        from y in Gen.Choose(0, size - 3)

        let origin = new Point(x, y)

        let interveningPoints = GetInterveningPoints(initialState.Settings, origin).ToArray()
        where interveningPoints.Length > 0
        from interveningPoint in Gen.Elements(interveningPoints)

        let now = DateTimeOffset.UnixEpoch

        select CreateScenario(initialState, origin, interveningPoint, now);

    public static Arbitrary<KoScenario> Arbitrary => Arb.From(Any, Shrink);

    private static IEnumerable<KoScenario> Shrink(KoScenario scenario) =>
        ShrinkSettings(scenario)
            .Concat(ShrinkPosition(scenario))
            .Concat(ShrinkInterveningPoint(scenario));

    private static IEnumerable<KoScenario> ShrinkSettings(KoScenario scenario)
    {
        var origin = GetOrigin(scenario);

        foreach (
            var settings in GameSettingsGenerators.ValidArbitrary.Shrinker(scenario.State.Settings)
        )
        {
            if (settings.Handicap != 0 || !IsValidOrigin(settings, origin))
            {
                continue;
            }

            var interveningPoints = GetInterveningPoints(settings, origin).ToArray();

            if (interveningPoints.Length == 0)
            {
                continue;
            }

            var interveningPoint = interveningPoints.Contains(scenario.InterveningPoint)
                ? scenario.InterveningPoint
                : interveningPoints[0];

            var initialState = GameLogic
                .CreateGame(scenario.State.Id, settings, scenario.Now)
                .AssertNoFailure();

            yield return CreateScenario(initialState, origin, interveningPoint, scenario.Now);
        }
    }

    private static IEnumerable<Point> ShrinkOrigin(Point origin)
    {
        if (origin.X > 0 || origin.Y > 0)
        {
            yield return new Point(0, 0);
        }

        if (origin.X > 0 && origin.Y > 0)
        {
            yield return new Point(0, origin.Y);
            yield return new Point(origin.X, 0);
        }
    }

    private static IEnumerable<KoScenario> ShrinkPosition(KoScenario scenario)
    {
        var settings = scenario.State.Settings;

        var initialState = GameLogic
            .CreateGame(scenario.State.Id, settings, scenario.Now)
            .AssertNoFailure();

        foreach (var origin in ShrinkOrigin(GetOrigin(scenario)))
        {
            var interveningPoints = GetInterveningPoints(settings, origin).ToArray();

            if (interveningPoints.Length == 0)
            {
                continue;
            }

            var interveningPoint = interveningPoints.Contains(scenario.InterveningPoint)
                ? scenario.InterveningPoint
                : interveningPoints[0];

            yield return CreateScenario(initialState, origin, interveningPoint, scenario.Now);
        }
    }

    private static IEnumerable<KoScenario> ShrinkInterveningPoint(KoScenario scenario) =>
        GetInterveningPoints(scenario.State.Settings, GetOrigin(scenario))
            .OrderBy(point => point.X)
            .ThenBy(point => point.Y)
            .TakeWhile(point => point != scenario.InterveningPoint)
            .Select(point => scenario with { InterveningPoint = point });

    private static Point GetOrigin(KoScenario scenario) =>
        new(scenario.Stone.Point.X - 2, scenario.Stone.Point.Y - 1);

    private static bool IsValidOrigin(GameSettings settings, Point origin) =>
        origin.X >= 0
        && origin.Y >= 0
        && origin.X + 3 < settings.BoardSize
        && origin.Y + 2 < settings.BoardSize;

    private static KoScenario CreateScenario(
        GameState initialState,
        Point origin,
        Point interveningPoint,
        DateTimeOffset now
    )
    {
        var finalState = PlayKoMoves(initialState, origin, now);
        var recapturePoint = Translate(new(2, 1), origin);

        return new KoScenario(
            finalState,
            recapturePoint.ToStone(PlayerColor.Black),
            interveningPoint,
            now
        );
    }

    private static GameState PlayKoMoves(
        GameState initialState,
        Point origin,
        DateTimeOffset now
    ) => KoMoves.Aggregate(initialState, (state, relativePoint) =>
        {
            var point = Translate(relativePoint, origin);
            var command = new GameCommand.Stone(CommandId.NewId(), state.NextPlayer, point);

            var outcome = GameLogic.ApplyGameCommand(state, command, now);

            return Assert.IsType<GameCommandOutcome.Applied>(outcome).State;
        });

    private static Point Translate(Point point, Point origin) =>
        new(point.X + origin.X, point.Y + origin.Y);

    private static IEnumerable<Point> GetInterveningPoints(GameSettings settings, Point origin) =>
        settings.BoardIntersections.Where(point =>
            point.X < origin.X - 1
            || point.X > origin.X + 4
            || point.Y < origin.Y - 1
            || point.Y > origin.Y + 3
        );
}
