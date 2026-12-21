using System.Collections.Immutable;
using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Services.Logic.Game;
using Tenuki.Tests.Utils.Generators.Domain;

namespace Tenuki.Services.Tests.Generators;

public static class Arbitraries
{
    private static Gen<GameLobbyStateWithExistingChallenge> GameLobbyStateWithExistingChallengeGen =>
        from state in GameLobbyStateGenerators.Waiting
        from challenge in GameChallengeGenerators.Valid.Where(x =>
            !state.Challenges.Any(c => c.Id == x.Id)
        )
        from index in Gen.Choose(0, state.Challenges.Count)
        let challenges = state.Challenges.Insert(index, challenge)
        select new GameLobbyStateWithExistingChallenge(
            state with
            {
                Challenges = challenges,
            },
            challenge
        );

    private static Gen<GameLobbyStateWithDuplicateChallenge> GameLobbyStateWithDuplicateChallengeGen =>
        from existing in GameLobbyStateWithExistingChallengeGen
        from settings in GameLobbySettingsGenerators.Valid
        select new GameLobbyStateWithDuplicateChallenge(
            existing.State,
            new GameChallenge(existing.Challenge.Id, settings)
        );

    private static Gen<GameLobbyStateWithUniqueChallenge> GameLobbyStateWithUniqueChallengeGen =>
        from state in GameLobbyStateGenerators.Waiting
        from gameChallenge in GameChallengeGenerators.Valid.Where(challenge =>
            !state.Challenges.Any(x => x.Id == challenge.Id)
        )
        select new GameLobbyStateWithUniqueChallenge(state, gameChallenge);

    private static Gen<GameLobbyState.Started> StartedGameLobbyStateGen =>
        from lobby in GameLobbyStateWithExistingChallengeGen
        from ownerColor in PlayerColorGenerators.Preferred(lobby.State.Settings.ColorPreference)
        select new GameLobbyState.Started(
            lobby.State.GameId,
            lobby.Challenge.ProposedSettings,
            lobby.Challenge.Id,
            ownerColor,
            lobby.State.Revision
        );

    public static Arbitrary<GameLobbyStateWithExistingChallenge> GameLobbyStateWithExistingChallenge() =>
        Arb.From(GameLobbyStateWithExistingChallengeGen);

    public static Arbitrary<GameLobbyStateWithUniqueChallenge> GameLobbyStateWithUniqueChallenge() =>
        Arb.From(GameLobbyStateWithUniqueChallengeGen);

    public static Arbitrary<GameLobbyStateWithDuplicateChallenge> GameLobbyStateWithDuplicateChallenge() =>
        Arb.From(GameLobbyStateWithDuplicateChallengeGen);

    public static Arbitrary<GameLobbyState.Started> StartedGameLobbyState() =>
        Arb.From(StartedGameLobbyStateGen);

    public static Arbitrary<GameLobbyState.Waiting> WaitingGameLobbyState() =>
        Arb.From(GameLobbyStateGenerators.Waiting);

    public static Arbitrary<GameChallenge> GameChallenge() =>
        Arb.From(GameChallengeGenerators.Valid);

    public static Arbitrary<GameSettings> GameSettings() => Arb.From(GameSettingsGenerators.Valid);

    private static Gen<InvalidHandicapScenario> InvalidHandicapScenarioGen =>
        from boardSize in Gen.Choose(1, 19)
        let settings = Commons.GameSettings.Default with
        {
            BoardSize = boardSize,
        }
        from handicap in Gen.Choose(-10, 20)
            .Where(value => !settings.ValidHandicaps.Contains(value))
        select new InvalidHandicapScenario(settings with { Handicap = handicap });

    public static Arbitrary<InvalidHandicapScenario> InvalidHandicapScenario() =>
        Arb.From(InvalidHandicapScenarioGen);

    public static Arbitrary<KoScenario> KoScenario() => KoScenarioGenerators.Arbitrary;

    public static Arbitrary<SuicideScenario> SuicideScenario() =>
        SuicideScenarioGenerators.Arbitrary;

    public static Arbitrary<LegalStoneScenario> LegalStoneScenario() =>
        LegalStoneScenarioGenerators.Arbitrary;

    public static Arbitrary<OutOfBoundsPoint> OutOfBoundsPoint()
    {
        var size = Commons.GameSettings.Default.BoardSize;

        var gen =
            from x in Gen.Choose(0, size - 1)
            from y in Gen.Choose(0, size - 1)
            from point in Gen.Elements(
                new Point(-1, y),
                new Point(size, y),
                new Point(x, -1),
                new Point(x, size)
            )
            select new OutOfBoundsPoint(point);

        return Arb.From(gen);
    }

    private static Gen<HandicapScenario> HandicapScenarioGen =>
        from boardSize in Gen.Choose(7, 19)
        let settings = Commons.GameSettings.Default with
        {
            BoardSize = boardSize,
        }
        from handicap in Gen.Elements(settings.ValidHandicaps.ToArray())
        select new HandicapScenario(settings with { Handicap = handicap });

    public static Arbitrary<HandicapScenario> HandicapScenario() => Arb.From(HandicapScenarioGen);
}
