using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Tenuki.Commons;

namespace Tenuki.Protocol;

[JsonPolymorphic(InferClosedTypePolymorphism = true)]
public closed record LobbyMessage
{
    public sealed record GameLobbiesAdded(ImmutableList<GameLobbyDescription> GameLobbies)
        : LobbyMessage();

    public sealed record GameLobbiesChanged(ImmutableList<GameLobbyDescription> GameLobbies)
        : LobbyMessage();

    public sealed record GameLobbiesRemoved(ImmutableList<GameId> GameIds) : LobbyMessage();
}
