using System.Collections.Immutable;
using Tenuki.Protocol;
using Tenuki.Server.Extensions;

namespace Tenuki.Server.Messaging;

internal static class IncomingMessageBatcher
{
    public static IEnumerable<OutgoingMessageBatch<TId>> Batch<TId>(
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
            };

            foreach (var outgoingMessage in outgoingMessages)
            {
                yield return outgoingMessage;
            }
        }
    }

    private static IEnumerable<OutgoingMessageBatch<TId>> BatchAddedGameLobbies<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyAdded>> addedGames
    )
    {
        var outgoingMessage = new OutgoingMessage.Lobby(
            new LobbyMessage.GameLobbiesAdded([.. addedGames.Select(x => x.Message.GameLobby)])
        );
        yield return new OutgoingMessageBatch<TId>(
            [outgoingMessage],
            [.. addedGames.Select(x => x.Id)]
        );
    }

    private static IEnumerable<OutgoingMessageBatch<TId>> BatchRemovedGameLobbies<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyRemoved>> removedGames
    )
    {
        var outgoingMessage = new OutgoingMessage.Lobby(
            new LobbyMessage.GameLobbiesRemoved([.. removedGames.Select(x => x.Message.GameId)])
        );

        yield return new OutgoingMessageBatch<TId>(
            [outgoingMessage],
            [.. removedGames.Select(x => x.Id)]
        );
    }

    private static IEnumerable<OutgoingMessageBatch<TId>> BatchChangedGameLobbies<TId>(
        IEnumerable<MessageEnvelope<TId, IncomingMessage.GameLobbyChanged>> messages
    )
    {
        var items = messages.ToArray();

        var states = items
            .GroupBy(x => x.Message.GameLobby.GameId)
            .Select(group => group.MaxBy(x => x.Message.GameLobby.Revision)!.Message.GameLobby)
            .ToImmutableList();

        var stateUpdates = states.Select(state => new OutgoingMessage.GameLobby(
            new GameLobbyMessage.StateUpdated(state.GameId, state.Revision, state)
        ));

        var lobbyUpdate = new OutgoingMessage.Lobby(
            new LobbyMessage.GameLobbiesChanged([.. states.Select(x => x.ToDescription())])
        );

        yield return new OutgoingMessageBatch<TId>(
            [.. stateUpdates, lobbyUpdate],
            [.. items.Select(x => x.Id)]
        );
    }

    private static IEnumerable<OutgoingMessageBatch<TId>> BatchChangedGames<TId>(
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

                var outgoingMessage = new OutgoingMessage.Game(gameMessage);

                yield return new OutgoingMessageBatch<TId>(
                    [outgoingMessage],
                    [.. batch.Select(x => x.Id)]
                );
            }
        }
    }
}
