using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Services.Logic.Game;
using Tenuki.Tests.Utils.Generators.Domain;

namespace Tenuki.Services.Tests.Generators;

internal static class LegalStoneScenarioGenerators
{
    private static IEnumerable<Point> GetLegalPoints(GameState state) =>
        state.Settings.BoardIntersections.Where(point =>
            GameLogic.ApplyGameCommand(
                state,
                new GameCommand.Stone(CommandId.NewId(), state.NextPlayer, point),
                DateTimeOffset.UnixEpoch
            ) is GameCommandOutcome.Applied
        );

    public static Gen<LegalStoneScenario> Any =>
        from state in GameStateGenerators.Reachable
        let legalPoints = GetLegalPoints(state)
        where legalPoints.Any()
        from point in Gen.Elements(legalPoints)
        select new LegalStoneScenario(
            state,
            new GameCommand.Stone(CommandId.NewId(), state.NextPlayer, point),
            DateTimeOffset.UnixEpoch
        );

    public static Arbitrary<LegalStoneScenario> Arbitrary => Arb.From(Any, Shrink);

    private static IEnumerable<LegalStoneScenario> Shrink(LegalStoneScenario scenario)
    {
        foreach (var state in GameStateGenerators.ReachableArbitrary.Shrinker(scenario.State))
        {
            var command = scenario.Command with { Color = state.NextPlayer };

            var outcome = GameLogic.ApplyGameCommand(state, command, scenario.Now);

            if (outcome is GameCommandOutcome.Applied)
            {
                yield return scenario with
                {
                    State = state,
                    Command = command,
                };
            }
        }
    }
}
