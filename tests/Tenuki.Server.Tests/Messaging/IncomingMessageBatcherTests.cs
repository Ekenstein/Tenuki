using System.Collections.Immutable;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Tenuki.Protocol;
using Tenuki.Server.Extensions;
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
    internal void Incoming_Message_Type_Determines_Outgoing_Message_Types(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);

        foreach (var batch in items.Batch())
        {
            var incoming = incomingById[batch.SourceIds[0]].Message;

            switch (incoming)
            {
                case IncomingMessage.GameLobbyAdded:
                    Assert.IsType<LobbyMessage.GameLobbiesAdded>(
                        Assert.IsType<OutgoingMessage.Lobby>(Assert.Single(batch.Messages)).Message
                    );
                    break;

                case IncomingMessage.GameLobbyRemoved:
                    Assert.IsType<LobbyMessage.GameLobbiesRemoved>(
                        Assert.IsType<OutgoingMessage.Lobby>(Assert.Single(batch.Messages)).Message
                    );
                    break;

                case IncomingMessage.GameChanged:
                    Assert.IsType<GameMessage.CommandsCommitted>(
                        Assert.IsType<OutgoingMessage.Game>(Assert.Single(batch.Messages)).Message
                    );
                    break;

                case IncomingMessage.GameLobbyChanged:
                    var lobbyUpdate = Assert.Single(batch.Messages.OfType<OutgoingMessage.Lobby>());

                    Assert.IsType<LobbyMessage.GameLobbiesChanged>(lobbyUpdate.Message);

                    var stateUpdates = batch.Messages.OfType<OutgoingMessage.GameLobby>().ToArray();

                    Assert.NotEmpty(stateUpdates);

                    Assert.All(stateUpdates, update =>
                        Assert.IsType<GameLobbyMessage.StateUpdated>(update.Message)
                    );

                    Assert.Equal(stateUpdates.Length + 1, batch.Messages.Count);
                    break;
            }
        }
    }

    [Property]
    internal void CommandsCommitted_Accurately_Represents_Its_Source_Messages(
        MessageEnvelope<Guid, IncomingMessage.GameChanged>[] items
    )
    {
        var incomingById = items.ToDictionary(x => x.Id);

        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        foreach (var batch in receivedMessages.Batch())
        {
            var sources = batch.SourceIds.Select(id => incomingById[id].Message).ToArray();

            var outgoing = Assert.IsType<OutgoingMessage.Game>(Assert.Single(batch.Messages));

            var message = Assert.IsType<GameMessage.CommandsCommitted>(outgoing.Message);

            Assert.Equal(sources[0].Game.Revision - 1, message.PreviousRevision);
            Assert.Equal(sources[^1].Game.Revision, message.Revision);

            Assert.All(sources, source => Assert.Equal(message.GameId, source.Game.Id));

            Assert.All(sources.Zip(sources.Skip(1)), pair =>
                Assert.Equal(pair.First.Game.Revision + 1, pair.Second.Game.Revision)
            );

            Assert.Equal(sources.SelectMany(x => x.CommittedCommands), message.Commands);
        }
    }

    [Property]
    internal void GameLobby_Changes_Produce_One_StateUpdated_Per_GameId(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        var expected = items.Select(x => x.Message.GameLobby.GameId).Distinct().ToHashSet();

        var actual = receivedMessages
            .Batch()
            .SelectMany(x => x.Messages)
            .OfType<OutgoingMessage.GameLobby>()
            .Select(x => Assert.IsType<GameLobbyMessage.StateUpdated>(x.Message))
            .Select(x => x.GameId)
            .ToArray();

        Assert.Equal(expected.Count, actual.Length);
        Assert.True(expected.SetEquals(actual));
    }

    [Property]
    internal void Batches_Always_Contain_Outgoing_Messages(
        MessageEnvelope<Guid, IncomingMessage>[] items
    )
    {
        Assert.All(items.Batch(), batch => Assert.NotEmpty(batch.Messages));
    }

    [Property]
    internal void Batches_Always_Contain_Source_Ids(MessageEnvelope<Guid, IncomingMessage>[] items)
    {
        Assert.All(items.Batch(), batch => Assert.NotEmpty(batch.SourceIds));
    }

    [Property]
    internal void GameLobby_Changes_Belong_To_A_Single_Batch(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        var batches = receivedMessages.Batch().ToArray();

        if (items.Length == 0)
        {
            Assert.Empty(batches);
            return;
        }

        var batch = Assert.Single(batches);

        Assert.Equal(items.Select(x => x.Id).Order(), batch.SourceIds.Order());
    }

    [Property]
    internal void GameLobby_Changes_Produce_Latest_Lobby_Descriptions(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        var expected = items
            .Select(x => x.Message.GameLobby)
            .GroupBy(x => x.GameId)
            .Select(group => group.MaxBy(x => x.Revision)!)
            .Select(x => x.ToDescription())
            .ToArray();

        var actual = receivedMessages
            .Batch()
            .SelectMany(x => x.Messages)
            .OfType<OutgoingMessage.Lobby>()
            .Select(x => Assert.IsType<LobbyMessage.GameLobbiesChanged>(x.Message))
            .SelectMany(x => x.GameLobbies)
            .ToArray();

        Assert.Equivalent(expected, actual, strict: true);
    }

    [Property]
    internal void GameLobby_State_And_Description_Projections_Are_Consistent(
        MessageEnvelope<Guid, IncomingMessage.GameLobbyChanged>[] items
    )
    {
        var receivedMessages = items.Select(x =>
            MessageEnvelope.Create(x.Id, (IncomingMessage)x.Message)
        );

        foreach (var batch in receivedMessages.Batch())
        {
            var expected = batch
                .Messages.OfType<OutgoingMessage.GameLobby>()
                .Select(x => Assert.IsType<GameLobbyMessage.StateUpdated>(x.Message))
                .Select(x => x.State.ToDescription())
                .ToArray();

            var lobby = Assert.Single(batch.Messages.OfType<OutgoingMessage.Lobby>());

            var message = Assert.IsType<LobbyMessage.GameLobbiesChanged>(lobby.Message);

            Assert.Equivalent(expected, message.GameLobbies, strict: true);
        }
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

        foreach (var batch in receivedMessages.Batch())
        {
            var sources = batch
                .SourceIds.Select(id => incomingById[id].Message.GameLobby)
                .ToLookup(x => x.GameId);

            foreach (var outgoing in batch.Messages.OfType<OutgoingMessage.GameLobby>())
            {
                var message = Assert.IsType<GameLobbyMessage.StateUpdated>(outgoing.Message);

                var gameLobbySources = sources[message.GameId];

                Assert.NotEmpty(gameLobbySources);

                var latest = gameLobbySources.MaxBy(x => x.Revision)!;

                Assert.Equal(latest.GameId, message.GameId);
                Assert.Equal(latest.Revision, message.Revision);
                Assert.Equal(latest, message.State);
            }
        }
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

        var batch = Assert.Single(items.Batch());

        var game = Assert.IsType<OutgoingMessage.Game>(Assert.Single(batch.Messages));

        var message = Assert.IsType<GameMessage.CommandsCommitted>(game.Message);

        Assert.Equal(changes[0].Game.Id, message.GameId);
        Assert.Equal(changes[0].Game.Revision - 1, message.PreviousRevision);
        Assert.Equal(changes[^1].Game.Revision, message.Revision);

        Assert.Equal(changes.SelectMany(x => x.CommittedCommands), message.Commands);

        Assert.Equal(items.Select(x => x.Id), batch.SourceIds);
    }
}
