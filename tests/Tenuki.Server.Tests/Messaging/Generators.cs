using System.Collections.Immutable;
using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Server.Messaging;

namespace Tenuki.Server.Tests.Messaging;

public static class Generators
{
    private static Gen<MessageEnvelope<Guid, TMessage>[]> CorrelatedMessagesGen<TMessage>(
        Func<GameId, long, Gen<TMessage>> messageGen
    )
    {
        return from count in Gen.Choose(0, 50)
            from gameIds in Gen.ListOf(GameIdGen, 3)
            from revisions in Gen.ArrayOf(Gen.Choose(1, 20), count)
            from gameIndices in Gen.ArrayOf(Gen.Choose(0, 2), count)
            from messages in Gen.CollectToSequence(
                Enumerable
                    .Range(0, count)
                    .Select(i => messageGen(gameIds[gameIndices[i]], revisions[i]))
            )
            select messages
                .Select(
                    (message, index) =>
                        MessageEnvelope.Create(new Guid(index + 1, 0, 0, new byte[8]), message)
                )
                .ToArray();
    }

    public static Gen<Point> PointGen =>
        from x in Gen.Choose(1, 19)
        from y in Gen.Choose(1, 19)
        select new Point(x, y);

    public static Gen<PlayerColor> PlayerColorGen => Gen.Elements(Enum.GetValues<PlayerColor>());
    public static Gen<GameId> GameIdGen =>
        ArbMap.Default.GeneratorFor<Guid>().Select(guid => new GameId(guid));

    public static Gen<CommandId> CommandIdGen =>
        ArbMap.Default.GeneratorFor<Guid>().Select(guid => new CommandId(guid));

    public static Gen<GameDescription> GameDescriptionGen =>
        from id in GameIdGen
        from revision in Gen.Choose(1, 1000)
        select new GameDescription(id, GameSettings.Default, revision);

    public static Gen<GameLobbyDescription> GameLobbyDescriptionGen =>
        from id in GameIdGen
        from revision in Gen.Choose(1, 1000)
        from settings in GameLobbySettingsGen
        from status in Gen.Elements(Enum.GetValues<GameLobbyStatus>())
        select new GameLobbyDescription(id, revision, settings, status);

    public static Gen<IncomingMessage.GameLobbyAdded> GameLobbyAddedGen =>
        GameLobbyDescriptionGen.Select(x => new IncomingMessage.GameLobbyAdded(x));

    public static Gen<IncomingMessage.GameLobbyRemoved> GameLobbyRemovedGen =>
        GameIdGen.Select(x => new IncomingMessage.GameLobbyRemoved(x));

    public static Gen<IncomingMessage.GameChanged> GameChangedGen =>
        from game in GameDescriptionGen
        from commands in Gen.ListOf(GameCommandGen)
        select new IncomingMessage.GameChanged(game, [.. commands]);

    public static Gen<IncomingMessage.GameLobbyDescriptionChanged> GameLobbyDescriptionChangedGen =>
        from lobby in GameLobbyDescriptionGen
        select new IncomingMessage.GameLobbyDescriptionChanged(lobby);

    public static Gen<ChallengeId> ChallengeIdGen =>
        ArbMap.Default.GeneratorFor<Guid>().Select(guid => new ChallengeId(guid));

    public static Gen<ColorPreference> ColorPreferenceGen =>
        Gen.Elements(Enum.GetValues<ColorPreference>());

    public static Gen<GameLobbySettings> GameLobbySettingsGen =>
        from colorPreference in ColorPreferenceGen
        select new GameLobbySettings(GameSettings.Default, colorPreference);

    public static Gen<GameChallenge> GameChallengeGen =>
        from id in ChallengeIdGen
        from settings in GameLobbySettingsGen
        select new GameChallenge(id, settings);

    public static Gen<GameLobbyState.Waiting> WaitingGameLobbyStateGen(
        GameId gameId,
        long revision
    ) =>
        from settings in GameLobbySettingsGen
        from challenges in Gen.ListOf(GameChallengeGen)
        select new GameLobbyState.Waiting(gameId, settings, [.. challenges], revision);

    public static Gen<GameLobbyState.Started> StartedGameLobbyStateGen(
        GameId gameId,
        long revision
    ) =>
        from settings in GameLobbySettingsGen
        from challengeId in ChallengeIdGen
        select new GameLobbyState.Started(gameId, settings, challengeId, revision);

    public static Gen<GameLobbyState> GameLobbyStateGen(GameId gameId, long revision) =>
        Gen.OneOf(
            WaitingGameLobbyStateGen(gameId, revision).Select(x => (GameLobbyState)x),
            StartedGameLobbyStateGen(gameId, revision).Select(x => (GameLobbyState)x)
        );

    public static Gen<IncomingMessage.GameLobbyChanged> GameLobbyChangedGen =>
        from gameId in GameIdGen
        from revision in Gen.Choose(1, 1000)
        from state in GameLobbyStateGen(gameId, revision)
        select new IncomingMessage.GameLobbyChanged(state);

    public static Gen<IncomingMessage> IncomingMessageGen =>
        Gen.OneOf(
            GameLobbyAddedGen.Select(x => (IncomingMessage)x),
            GameChangedGen.Select(x => (IncomingMessage)x),
            GameLobbyRemovedGen.Select(x => (IncomingMessage)x),
            GameLobbyDescriptionChangedGen.Select(x => (IncomingMessage)x),
            GameLobbyChangedGen.Select(x => (IncomingMessage)x)
        );

    public static Gen<ImmutableList<IncomingMessage.GameChanged>> ConsecutiveGameChangesGen =>
        from gameId in GameIdGen
        from startRevision in Gen.Choose(1, 1000)
        from count in Gen.Choose(1, 20)
        from commands in Gen.ListOf(GameCommandGen, count)
        select Enumerable
            .Range(0, count)
            .Select(i => new IncomingMessage.GameChanged(
                new GameDescription(gameId, GameSettings.Default, startRevision + i),
                [commands[i]]
            ))
            .ToImmutableList();

    public static Gen<GameCommand.Pass> PassCommandGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.Pass(id, color);

    public static Gen<GameCommand.Resign> ResignCommandGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.Resign(id, color);

    public static Gen<GameCommand.Stone> StoneCommandGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        from point in PointGen
        select new GameCommand.Stone(id, color, point);

    public static Gen<GameCommand.RequestUndo> RequestUndoGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.RequestUndo(id, color);

    public static Gen<GameCommand.AcceptUndo> AcceptUndoGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.AcceptUndo(id, color);

    public static Gen<GameCommand.RejectUndo> RejectUndoGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.RejectUndo(id, color);

    public static Gen<GameCommand.MarkDeadStones> MarkDeadStonesGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        from points in Gen.ArrayOf(PointGen)
        select new GameCommand.MarkDeadStones(id, color, [.. points]);

    public static Gen<GameCommand.UnmarkDeadStones> UnmarkDeadStonesGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        from points in Gen.ArrayOf(PointGen)
        select new GameCommand.UnmarkDeadStones(id, color, [.. points]);

    public static Gen<GameCommand.AcceptScore> AcceptScoreGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.AcceptScore(id, color);

    public static Gen<GameCommand.ResumePlay> ResumePlayGen =>
        from id in CommandIdGen
        from color in PlayerColorGen
        select new GameCommand.ResumePlay(id, color);

    public static Gen<GameCommand> GameCommandGen =>
        Gen.OneOf(
            PassCommandGen.Select(x => (GameCommand)x),
            StoneCommandGen.Select(x => (GameCommand)x),
            ResignCommandGen.Select(x => (GameCommand)x),
            RequestUndoGen.Select(x => (GameCommand)x),
            AcceptUndoGen.Select(x => (GameCommand)x),
            RejectUndoGen.Select(x => (GameCommand)x),
            MarkDeadStonesGen.Select(x => (GameCommand)x),
            UnmarkDeadStonesGen.Select(x => (GameCommand)x),
            AcceptScoreGen.Select(x => (GameCommand)x),
            ResumePlayGen.Select(x => (GameCommand)x)
        );

    public static Gen<MessageEnvelope<Guid, IncomingMessage>> ReceivedMessageGen =>
        from id in ArbMap.Default.GeneratorFor<Guid>()
        from incomingMessage in IncomingMessageGen
        select MessageEnvelope.Create(id, incomingMessage);

    public static Arbitrary<MessageEnvelope<Guid, IncomingMessage>> ReceivedMessageArbitrary() =>
        Arb.From(ReceivedMessageGen);

    public static Arbitrary<MessageEnvelope<
        Guid,
        IncomingMessage.GameChanged
    >[]> GameChangedMessages() =>
        Arb.From(
            CorrelatedMessagesGen(
                (gameId, revision) =>
                    from commands in Gen.ListOf(GameCommandGen)
                    select new IncomingMessage.GameChanged(
                        new GameDescription(gameId, GameSettings.Default, revision),
                        [.. commands]
                    )
            )
        );

    public static Arbitrary<
        ImmutableList<IncomingMessage.GameChanged>
    > ConsecutiveGameChangesArbitrary() => Arb.From(ConsecutiveGameChangesGen);

    public static Arbitrary<MessageEnvelope<
        Guid,
        IncomingMessage.GameLobbyDescriptionChanged
    >[]> GameLobbyDescriptionChangedMessages() =>
        Arb.From(
            CorrelatedMessagesGen(
                (gameId, revision) =>
                    from status in Gen.Elements(Enum.GetValues<GameLobbyStatus>())
                    select new IncomingMessage.GameLobbyDescriptionChanged(
                        new GameLobbyDescription(
                            gameId,
                            revision,
                            GameLobbySettings.Default,
                            status
                        )
                    )
            )
        );

    public static Arbitrary<MessageEnvelope<
        Guid,
        IncomingMessage.GameLobbyChanged
    >[]> GameLobbyChangedMessages() =>
        Arb.From(
            CorrelatedMessagesGen(
                (gameId, revision) =>
                    GameLobbyStateGen(gameId, revision)
                        .Select(state => new IncomingMessage.GameLobbyChanged(state))
            )
        );
}
