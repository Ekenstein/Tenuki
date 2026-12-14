using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Tenuki.Commons;
using Tenuki.Protocol;

namespace Tenuki.Server.Messaging;

[JsonPolymorphic(InferClosedTypePolymorphism = true)]
internal closed record IncomingMessage
{
    internal sealed record GameLobbyAdded(GameLobbyDescription GameLobby) : IncomingMessage;

    internal sealed record GameLobbyRemoved(GameId GameId) : IncomingMessage;

    internal sealed record GameChanged(
        GameDescription Game,
        ImmutableList<GameCommand> CommittedCommands
    ) : IncomingMessage;

    internal sealed record GameLobbyChanged(GameLobbyState GameLobby) : IncomingMessage;

    internal sealed record GameLobbyDescriptionChanged(GameLobbyDescription GameLobby)
        : IncomingMessage;
}
