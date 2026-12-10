using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Tenuki.Commons;
using Tenuki.Protocol;

namespace Tenuki.Server.Messaging;

[JsonPolymorphic(InferClosedTypePolymorphism = true)]
public closed record IncomingMessage
{
    public sealed record GameLobbyAdded(GameLobbyDescription GameLobby) : IncomingMessage;

    public sealed record GameLobbyRemoved(GameId GameId) : IncomingMessage;

    public sealed record GameChanged(
        GameDescription Game,
        ImmutableList<GameCommand> CommittedCommands
    ) : IncomingMessage;

    public sealed record GameLobbyChanged(GameLobbyState GameLobby) : IncomingMessage;

    public sealed record GameLobbyDescriptionChanged(GameLobbyDescription GameLobby)
        : IncomingMessage;
}
