using Tenuki.Protocol;

namespace Tenuki.Server.Messaging;

internal static class IncomingMessageBatcher
{
    public static IEnumerable<OutgoingMessage<TId>> Batch<TId>(
        this IEnumerable<MessageEnvelope<TId, IncomingMessage>> receivedMessages
    )
    {
        var batches = receivedMessages.GroupAdjacentBy(
            (a, b) => a.Message.GetType() == b.Message.GetType()
        );

        foreach (var batch in batches)
        {
            var outgoingMessages = batch[0].Message switch
            {
                IncomingMessage.GameLobbyAdded => BatchAddedGameLobbies(
                    batch.Select(x => x.Narrow<IncomingMessage.GameLobbyAdded>())
                ),
                IncomingMessage.GameLobbyRemoved => BatchRemovedGameLobbies(
                    batch.Select(x => x.Narrow<IncomingMessage.GameLobbyRemoved>())
                ),
                IncomingMessage.GameChanged => BatchChangedGames(
                    batch.Select(x => x.Narrow<IncomingMessage.GameChanged>())
                ),
                IncomingMessage.GameLobbyChanged => BatchChangedGameLobbies(
                    batch.Select(x => x.Narrow<IncomingMessage.GameLobbyChanged>())
                ),
                IncomingMessage.GameLobbyDescriptionChanged => BatchChangedGameLobbyDescriptions(
                    batch.Select(x => x.Narrow<IncomingMessage.GameLobbyDescriptionChanged>())
                ),
            };

            foreach (var outgoingMessage in outgoingMessages)
            {
                yield return outgoingMessage;
            }
        }
    }

    private static IEnumerable<OutgoingMessage<TId>> BatchChangedGameLobbyDescriptions<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyDescriptionChanged>> messages
    )
    {
        var items = messages.ToArray();

        var descriptions = items
            .GroupBy(x => x.Message.GameLobby.Id)
            .Select(group => group.MaxBy(x => x.Message.GameLobby.Revision)!.Message.GameLobby);

        yield return new OutgoingMessage<TId>.Lobby(
            new LobbyMessage.GameLobbiesChanged([.. descriptions]),
            [.. items.Select(x => x.Id)]
        );
    }

    private static IEnumerable<OutgoingMessage<TId>> BatchAddedGameLobbies<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyAdded>> addedGames
    )
    {
        yield return new OutgoingMessage<TId>.Lobby(
            new LobbyMessage.GameLobbiesAdded([.. addedGames.Select(x => x.Message.GameLobby)]),
            [.. addedGames.Select(x => x.Id)]
        );
    }

    private static IEnumerable<OutgoingMessage<TId>> BatchRemovedGameLobbies<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyRemoved>> removedGames
    )
    {
        yield return new OutgoingMessage<TId>.Lobby(
            new LobbyMessage.GameLobbiesRemoved([.. removedGames.Select(x => x.Message.GameId)]),
            [.. removedGames.Select(x => x.Id)]
        );
    }

    private static IEnumerable<OutgoingMessage<TId>> BatchChangedGameLobbies<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyChanged>> messages
    )
    {
        foreach (var group in messages.GroupBy(x => x.Message.GameLobby.GameId))
        {
            var latest = group.MaxBy(x => x.Message.GameLobby.Revision)!;
            var state = latest.Message.GameLobby;

            yield return new OutgoingMessage<TId>.GameLobby(
                new GameLobbyMessage.StateUpdated(state.GameId, state.Revision, state),
                [.. group.Select(x => x.Id)]
            );
        }
    }

    private static IEnumerable<OutgoingMessage<TId>> BatchChangedGames<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameChanged>> changedGames
    )
    {
        foreach (var gameChangedById in changedGames.GroupBy(x => x.Message.Game.Id))
        {
            var orderedByRevision = gameChangedById.OrderBy(x => x.Message.Game.Revision);
            var batches = orderedByRevision.GroupAdjacentBy(
                (a, b) => a.Message.Game.Revision + 1 == b.Message.Game.Revision
            );

            foreach (var batch in batches)
            {
                var first = batch[0];
                var latest = batch[^1];
                var allCommands = batch.SelectMany(x => x.Message.CommittedCommands);

                var gameMessage = new GameMessage.CommandsCommitted(
                    GameId: gameChangedById.Key,
                    PreviousRevision: first.Message.Game.Revision - 1,
                    Revision: latest.Message.Game.Revision,
                    Commands: [.. allCommands]
                );

                yield return new OutgoingMessage<TId>.Game(
                    gameMessage,
                    [.. batch.Select(x => x.Id)]
                );
            }
        }
    }
}
