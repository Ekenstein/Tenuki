namespace Tenuki.Commons;

public sealed record GameDescription(GameId Id, GameSettings Settings, long Revision);
