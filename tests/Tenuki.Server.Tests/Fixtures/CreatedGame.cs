using Tenuki.Commons;

namespace Tenuki.Server.Tests.Fixtures;

public sealed record CreatedGame(
    GameState State,
    string OwnerToken,
    string ChallengerToken,
    string BlackToken,
    string WhiteToken
);
