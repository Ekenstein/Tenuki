using Tenuki.Commons;

namespace Tenuki.Services.Application.Game;

public sealed record GameEntry(GameState State, GameOwnership Ownership);
