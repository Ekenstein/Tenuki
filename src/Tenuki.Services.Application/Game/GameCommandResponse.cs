using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Tenuki.Commons;

namespace Tenuki.Services.Application.Game;

[JsonPolymorphic(InferClosedTypePolymorphism = true)]
public closed record GameCommandResponse
{
    public sealed record Applied(long Revision) : GameCommandResponse;

    public sealed record Rejected(ImmutableList<Error> Errors) : GameCommandResponse;

    public sealed record TimeExpired(long Revision) : GameCommandResponse;

    public sealed record RevisionMismatch : GameCommandResponse;

    public sealed record NotFound(GameId GameId) : GameCommandResponse;

    public sealed record Forbidden : GameCommandResponse;
}
