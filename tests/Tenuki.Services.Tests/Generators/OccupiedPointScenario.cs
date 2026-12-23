using Tenuki.Commons;

namespace Tenuki.Services.Tests.Generators;

public sealed record OccupiedPointScenario(
    BoardPosition Position,
    Stone Stone,
    GameSettings Settings
);
