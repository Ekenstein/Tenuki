using System.Collections.Immutable;
using Tenuki.Commons;

namespace Tenuki.Services.Application.GameLobby;

public closed record RemoveGameLobbyOutcome
{
    public sealed record NotFound(GameId GameId) : RemoveGameLobbyOutcome;

    public sealed record Forbidden : RemoveGameLobbyOutcome;

    public sealed record Success : RemoveGameLobbyOutcome;

    public sealed record RevisionMismatch : RemoveGameLobbyOutcome;

    public sealed record Failure(ImmutableList<Error> Errors) : RemoveGameLobbyOutcome;
}
