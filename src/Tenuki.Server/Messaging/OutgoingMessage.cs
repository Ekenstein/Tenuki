using System.Collections.Immutable;
using Tenuki.Protocol;

namespace Tenuki.Server.Messaging;

internal closed record OutgoingMessage<TId>(ImmutableList<TId> SourceIds)
{
    internal sealed record Game(GameMessage Message, ImmutableList<TId> SourceIds)
        : OutgoingMessage<TId>(SourceIds);

    internal sealed record Lobby(LobbyMessage Message, ImmutableList<TId> SourceIds)
        : OutgoingMessage<TId>(SourceIds);

    internal sealed record GameLobby(GameLobbyMessage Message, ImmutableList<TId> SourceIds)
        : OutgoingMessage<TId>(SourceIds);
}
