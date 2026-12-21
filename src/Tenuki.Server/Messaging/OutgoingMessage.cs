using Tenuki.Protocol;

namespace Tenuki.Server.Messaging;

internal closed record OutgoingMessage
{
    internal sealed record Game(GameMessage Message) : OutgoingMessage;

    internal sealed record Lobby(LobbyMessage Message) : OutgoingMessage;

    internal sealed record GameLobby(GameLobbyMessage Message) : OutgoingMessage;
}
