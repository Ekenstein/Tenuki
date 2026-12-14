using System.Collections.Immutable;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Tenuki.Protocol;
using Tenuki.Server.Messaging;
using Xunit;

namespace Tenuki.Server.Tests.Messaging;

[Properties(Arbitrary = [typeof(Generators)])]
public sealed class IncomingMessageBatcherTests
{
    [Fact]
    public void Empty_Input_Gives_Empty_Output()
    {
        var result = IncomingMessageBatcher.Batch<Guid>([]);
        Assert.Empty(result);
    }

    [Property]
    internal bool Every_Source_Id_Is_Represented_Exactly_Once(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        var expected = items.Select(x => x.Id).Order();

        var actual = items.Batch().SelectMany(x => x.SourceIds).Order();

        return expected.SequenceEqual(actual);
    }

    [Property]
    internal void Batch_Is_Deterministic(MessageEnvelope<Guid, IncomingMessage>[] items)
    {
        var result1 = items.Batch().ToArray();
        var result2 = items.Batch().ToArray();
        Assert.Equivalent(result1, result2, strict: true);
    }

    [Property]
    internal bool Batches_Only_Contain_Messages_Of_The_Same_Type(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);

        return items
            .Batch()
            .All(batch =>
                batch.SourceIds.Select(id => incomingById[id].Message.GetType()).Distinct().Count()
                == 1
            );
    }

    [Property]
    internal bool OutgoingMessage_Type_Represents_The_Incoming_Message_Type(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);
        return items
            .Batch()
            .All(batch =>
            {
                var incomingType = incomingById[batch.SourceIds[0]].Message;
                return (incomingType, batch) switch
                {
                    (
                        IncomingMessage.GameLobbyAdded,
                        OutgoingMessage<Guid>.Lobby { Message: LobbyMessage.GameLobbiesAdded }
                    ) => true,
                    (
                        IncomingMessage.GameLobbyRemoved,
                        OutgoingMessage<Guid>.Lobby { Message: LobbyMessage.GameLobbiesRemoved }
                    ) => true,
                    (
                        IncomingMessage.GameChanged,
                        OutgoingMessage<Guid>.Game { Message: GameMessage.CommandsCommitted }
                    ) => true,
                    (
                        IncomingMessage.GameLobbyChanged,
                        OutgoingMessage<Guid>.GameLobby { Message: GameLobbyMessage.StateUpdated }
                    ) => true,
                    (
                        IncomingMessage.GameLobbyDescriptionChanged,
                        OutgoingMessage<Guid>.Lobby { Message: LobbyMessage.GameLobbiesChanged }
                    ) => true,
                    (_, _) => false,
                };
            });
    }

    [Property]
    internal bool CommandsCommitted_Accurately_Represents_Its_Source_Messages(
        MessageEnvelope<Guid, IncomingMessage.GameChanged>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);

        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        return receivedMessages
            .Batch()
            .All(outgoing =>
            {
                var sources = outgoing.SourceIds.Select(id => incomingById[id].Message).ToArray();

                var first = sources[0].Game;
                var last = sources[^1].Game;

                return outgoing
                        is OutgoingMessage<Guid>.Game
                        {
                            Message: GameMessage.CommandsCommitted message
                        }
                    && message.PreviousRevision == first.Revision - 1
                    && message.Revision == last.Revision
                    && sources.All(x => x.Game.Id == message.GameId)
                    && sources
                        .Zip(sources.Skip(1))
                        .All(pair => pair.First.Game.Revision + 1 == pair.Second.Game.Revision)
                    && sources.SelectMany(x => x.CommittedCommands).SequenceEqual(message.Commands);
            });
    }

    [Property]
    internal void GameLobby_Changes_Produce_One_Message_Per_GameId(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        var expected = items.Select(x => x.Message.GameLobby.GameId).Distinct().ToHashSet();

        var actual = receivedMessages
            .Batch()
            .Select(x => Assert.IsType<OutgoingMessage<Guid>.GameLobby>(x))
            .Select(x => Assert.IsType<GameLobbyMessage.StateUpdated>(x.Message))
            .Select(x => x.GameId)
            .ToArray();

        Assert.Equal(expected.Count, actual.Length);
        Assert.True(expected.SetEquals(actual));
    }

    [Property]
    internal void GameLobby_Changes_Are_Coalesced_To_Latest_Revision(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyChanged>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);

        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        foreach (var outgoing in receivedMessages.Batch())
        {
            var gameLobby = Assert.IsType<OutgoingMessage<Guid>.GameLobby>(outgoing);

            var message = Assert.IsType<GameLobbyMessage.StateUpdated>(gameLobby.Message);

            var sources = outgoing
                .SourceIds.Select(id => incomingById[id].Message.GameLobby)
                .ToArray();

            var latest = sources.MaxBy(x => x.Revision)!;

            Assert.All(sources, x => Assert.Equal(message.GameId, x.GameId));

            Assert.Equal(latest.GameId, message.GameId);
            Assert.Equal(latest.Revision, message.Revision);
            Assert.Equal(latest, message.State);
        }
    }

    [Property]
    internal void GameLobby_Descriptions_Are_Coalesced_To_Latest_Revision(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyDescriptionChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        var expected = items
            .Select(x => x.Message.GameLobby)
            .GroupBy(x => x.Id)
            .Select(group => group.MaxBy(x => x.Revision)!)
            .ToHashSet();

        var actual = receivedMessages
            .Batch()
            .Select(x => Assert.IsType<OutgoingMessage<Guid>.Lobby>(x))
            .Select(x => Assert.IsType<LobbyMessage.GameLobbiesChanged>(x.Message))
            .SelectMany(x => x.GameLobbies)
            .ToArray();

        Assert.Equal(expected.Count, actual.Length);
        Assert.True(expected.SetEquals(actual));
    }

    [Property]
    internal void GameLobby_Description_Changes_Produce_A_Single_Lobby_Message(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyDescriptionChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        var outgoing = receivedMessages.Batch().ToArray();

        if (items.Length == 0)
        {
            Assert.Empty(outgoing);
            return;
        }

        var batch = Assert.Single(outgoing);

        var lobby = Assert.IsType<OutgoingMessage<Guid>.Lobby>(batch);

        Assert.IsType<LobbyMessage.GameLobbiesChanged>(lobby.Message);

        Assert.Equal(items.Select(x => x.Id).Order(), batch.SourceIds.Order());
    }

    [Property]
    internal void Batches_Do_Not_Cross_Message_Type_Boundaries(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        var groupById = new Dictionary<Guid, int>();

        var groupIndex = 0;
        Type? previousType = null;

        foreach (var item in items)
        {
            var currentType = item.Message.GetType();

            if (previousType != null && previousType != currentType)
            {
                groupIndex++;
            }

            groupById.Add(item.Id, groupIndex);
            previousType = currentType;
        }

        foreach (var batch in items.Batch())
        {
            var groups = batch.SourceIds.Select(id => groupById[id]).Distinct();

            Assert.Single(groups);
        }
    }

    [Property]
    internal void Batches_Preserve_Message_Type_Order(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);

        var expected = items.Select(x => x.Message.GetType()).ToArray();

        var actual = items
            .Batch()
            .SelectMany(x => x.SourceIds)
            .Select(id => incomingById[id].Message.GetType())
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Property]
    internal void Consecutive_Game_Changes_Are_Merged_Into_A_Single_Batch(
        ImmutableList<IncomingMessage.GameChanged> changes
    )
    {
        var items = changes
            .Select((change, index) => MessageEnvelope.Create(index, (IncomingMessage)change))
            .ToArray();

        var outgoing = Assert.Single(items.Batch());

        var game = Assert.IsType<OutgoingMessage<int>.Game>(outgoing);

        var message = Assert.IsType<GameMessage.CommandsCommitted>(game.Message);

        Assert.Equal(changes[0].Game.Id, message.GameId);
        Assert.Equal(changes[0].Game.Revision - 1, message.PreviousRevision);
        Assert.Equal(changes[^1].Game.Revision, message.Revision);

        Assert.Equal(changes.SelectMany(x => x.CommittedCommands), message.Commands);

        Assert.Equal(items.Select(x => x.Id), outgoing.SourceIds);
    }
}
