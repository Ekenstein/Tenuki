using System.Collections.Immutable;
using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Protocol;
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

    private static IEnumerable<Point> GetLegalPoints(GameState state) =>
        state.Settings.BoardIntersections.Where(point =>
            GameLogic.ApplyGameCommand(
                state,
                new GameCommand.Stone(new(), state.NextPlayer, point),
                DateTimeOffset.UnixEpoch
            ) is GameCommandOutcome.Applied
        );

    private static Gen<LegalStoneScenario> LegalStoneScenarioGen =>
        from state in GameStateGenerators.Reachable
        let legalPoints = GetLegalPoints(state).ToArray()
        where legalPoints.Length > 0
        from point in Gen.Elements(legalPoints)
        select new LegalStoneScenario(
            state,
            new GameCommand.Stone(new(), state.NextPlayer, point),
            DateTimeOffset.UnixEpoch
        );

    private static Gen<SuicideScenario> SuicideScenarioGen =>
        from color in Gen.Elements(Enum.GetValues<PlayerColor>())
        let settings = Commons.GameSettings.Default
        from x in Gen.Choose(0, settings.BoardSize - 1)
        from y in Gen.Choose(0, settings.BoardSize - 1)
        let centerPoint = new Point(x, y)
        let surroundingStones = centerPoint
            .GetAdjacentPoints(settings)
            .Select(point => point.ToStone(color))
        let boardPosition = BoardPosition.Empty.AddStones(surroundingStones)
        select new SuicideScenario(boardPosition, centerPoint.ToStone(color.Opponent), settings);

    private static Gen<KoScenario> KoScenarioGen =>
        from color in Gen.Elements(Enum.GetValues<PlayerColor>())
        let settings = Commons.GameSettings.Default
        from x in Gen.Choose(1, settings.BoardSize - 2)
        from y in Gen.Choose(1, settings.BoardSize - 3)
        let point = new Point(x, y)
        let opponent = color.Opponent

        let surroundingStones = new[]
        {
            new Point(x - 1, y).ToStone(opponent),
            new Point(x + 1, y).ToStone(opponent),
            new Point(x, y - 1).ToStone(opponent),
        }

        let supportingStones = new[]
        {
            new Point(x - 1, y + 1).ToStone(color),
            new Point(x + 1, y + 1).ToStone(color),
            new Point(x, y + 2).ToStone(color),
        }

        let capturingPoint = new Point(x, y + 1)
        let now = DateTimeOffset.UnixEpoch
        let initial = GameLogic.CreateGame(GameId.NewId(), settings, now).ValueOrThrow()

        let stones = supportingStones
            .Zip(surroundingStones)
            .SelectMany(pair => new[] { pair.First, pair.Second })
            .Append(point.ToStone(color))

        let history = BuildHistory(stones, initial.NextPlayer)
            .Add(new BoardEvent.Stone(opponent, capturingPoint))

        let state = initial with
        {
            History = history,
            CurrentBoard = history
                .Replay(settings)
                .ValueOrThrow(errors => new InvalidOperationException(
                    $"Failed to replay position, errors: {string.Join(", ", errors.Select(x => x.Code))}"
                )),
        }

        select new KoScenario(state, point.ToStone(color), now);

    private static ImmutableList<BoardEvent> BuildHistory(
        IEnumerable<Stone> stones,
        PlayerColor nextPlayer
    )
    {
        var history = ImmutableList<BoardEvent>.Empty;

        foreach (var stone in stones)
        {
            if (nextPlayer != stone.Color)
            {
                history = history.Add(new BoardEvent.Pass(nextPlayer));
                nextPlayer = nextPlayer.Opponent;
            }

            history = history.Add(new BoardEvent.Stone(stone.Color, stone.Point));

            nextPlayer = nextPlayer.Opponent;
        }

        return history;
    }

    public static Arbitrary<KoScenario> KoScenario() => Arb.From(KoScenarioGen);

    public static Arbitrary<SuicideScenario> SuicideScenario() => Arb.From(SuicideScenarioGen);

    public static Arbitrary<LegalStoneScenario> LegalStoneScenario() =>
        Arb.From(LegalStoneScenarioGen);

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
