namespace Tenuki.Commons;

public sealed record GameLobbyDescription(
    GameId Id,
    long Revision,
    GameLobbySettings Settings,
    GameLobbyStatus Status
);
