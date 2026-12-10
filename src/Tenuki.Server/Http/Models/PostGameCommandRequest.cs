using Tenuki.Protocol;

namespace Tenuki.Server.Http.Models;

public sealed record PostGameCommandRequest(long ExpectedRevision, GameCommand Command);
