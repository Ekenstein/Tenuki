using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Tenuki.Commons;

[JsonPolymorphic(InferClosedTypePolymorphism = true)]
public closed record GameLobbyState(GameId GameId, GameLobbySettings Settings, long Revision)
{
    public sealed record Waiting(
        GameId GameId,
        GameLobbySettings Settings,
        ImmutableList<GameChallenge> Challenges,
        long Revision
    ) : GameLobbyState(GameId, Settings, Revision);

    public sealed record Started(
        GameId GameId,
        GameLobbySettings Settings,
        ChallengeId AcceptedChallengeId,
        PlayerColor OwnerColor,
        long Revision
    ) : GameLobbyState(GameId, Settings, Revision);
}
