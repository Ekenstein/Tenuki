using System.Collections.Immutable;
using FsCheck;
using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Server.Messaging;
using Tenuki.Tests.Utils.Generators.Domain;

namespace Tenuki.Server.Tests.Messaging;

public static class Generators
{
    private static Gen<MessageEnvelope<Guid, TMessage>[]> CorrelatedMessagesGen<TMessage>(
        Func<GameId, long, Gen<TMessage>> messageGen
    )
    {
        return from count in Gen.Choose(0, 50)
            from gameIds in Gen.ListOf(GameIdGenerators.Any, 3)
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

    internal static Gen<IncomingMessage.GameLobbyAdded> GameLobbyAddedGen =>
        GameLobbyDescriptionGenerators.Any.Select(x => new IncomingMessage.GameLobbyAdded(x));

    internal static Gen<IncomingMessage.GameLobbyRemoved> GameLobbyRemovedGen =>
        GameIdGenerators.Any.Select(x => new IncomingMessage.GameLobbyRemoved(x));

    internal static Gen<IncomingMessage.GameChanged> GameChangedGen =>
        from game in GameDescriptionGenerators.Any
        from commands in Gen.ListOf(GameCommandGenerators.Any)
        select new IncomingMessage.GameChanged(game, [.. commands]);

    internal static Gen<IncomingMessage.GameLobbyDescriptionChanged> GameLobbyDescriptionChangedGen =>
        from lobby in GameLobbyDescriptionGenerators.Any
        select new IncomingMessage.GameLobbyDescriptionChanged(lobby);

    public static Gen<GameChallenge> GameChallengeGen =>
        from id in ChallengeIdGenerators.Any
        from settings in GameLobbySettingsGenerators.Valid
        select new GameChallenge(id, settings);

    public static Gen<GameLobbyState.Waiting> WaitingGameLobbyStateGen(
        GameId gameId,
        long revision
    ) =>
        from settings in GameLobbySettingsGenerators.Valid
        from challenges in Gen.ListOf(GameChallengeGen)
        select new GameLobbyState.Waiting(gameId, settings, [.. challenges], revision);

    public static Gen<GameLobbyState.Started> StartedGameLobbyStateGen(
        GameId gameId,
        long revision
    ) =>
        from settings in GameLobbySettingsGenerators.Valid
        from challengeId in ChallengeIdGenerators.Any
        from ownerColor in PlayerColorGenerators.Any
        select new GameLobbyState.Started(gameId, settings, challengeId, ownerColor, revision);

    public static Gen<GameLobbyState> GameLobbyStateGen(GameId gameId, long revision) =>
        Gen.OneOf(
            WaitingGameLobbyStateGen(gameId, revision).Select(x => (GameLobbyState)x),
            StartedGameLobbyStateGen(gameId, revision).Select(x => (GameLobbyState)x)
        );

    internal static Gen<IncomingMessage.GameLobbyChanged> GameLobbyChangedGen =>
        from gameId in GameIdGenerators.Any
        from revision in Gen.Choose(1, 1000)
        from state in GameLobbyStateGen(gameId, revision)
        select new IncomingMessage.GameLobbyChanged(state);

    internal static Gen<IncomingMessage> IncomingMessageGen =>
        Gen.OneOf(
            GameLobbyAddedGen.Select(x => (IncomingMessage)x),
            GameChangedGen.Select(x => (IncomingMessage)x),
            GameLobbyRemovedGen.Select(x => (IncomingMessage)x),
            GameLobbyDescriptionChangedGen.Select(x => (IncomingMessage)x),
            GameLobbyChangedGen.Select(x => (IncomingMessage)x)
        );

    internal static Gen<ImmutableList<IncomingMessage.GameChanged>> ConsecutiveGameChangesGen =>
        from gameId in GameIdGenerators.Any
        from startRevision in Gen.Choose(1, 1000)
        from count in Gen.Choose(1, 20)
        from commands in Gen.ListOf(GameCommandGenerators.Any, count)
        select Enumerable
            .Range(0, count)
            .Select(i => new IncomingMessage.GameChanged(
                new GameDescription(gameId, GameSettings.Default, startRevision + i),
                [commands[i]]
            ))
            .ToImmutableList();

    internal static Gen<MessageEnvelope<Guid, IncomingMessage>> ReceivedMessageGen =>
        from id in ArbMap.Default.GeneratorFor<Guid>()
        from incomingMessage in IncomingMessageGen
        select MessageEnvelope.Create(id, incomingMessage);

    internal static Arbitrary<MessageEnvelope<Guid, IncomingMessage>> ReceivedMessageArbitrary() =>
        Arb.From(ReceivedMessageGen);

    internal static Arbitrary<MessageEnvelope<
        Guid,
        IncomingMessage.GameChanged
    >[]> GameChangedMessages() =>
        Arb.From(
            CorrelatedMessagesGen(
                (gameId, revision) =>
                    from commands in Gen.ListOf(GameCommandGenerators.Any)
                    select new IncomingMessage.GameChanged(
                        new GameDescription(gameId, GameSettings.Default, revision),
                        [.. commands]
                    )
            )
        );

    internal static Arbitrary<
        ImmutableList<IncomingMessage.GameChanged>
    > ConsecutiveGameChangesArbitrary() => Arb.From(ConsecutiveGameChangesGen);

    internal static Arbitrary<MessageEnvelope<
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

    internal static Arbitrary<MessageEnvelope<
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
