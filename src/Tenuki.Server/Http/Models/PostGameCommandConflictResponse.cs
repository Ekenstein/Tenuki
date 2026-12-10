using System.Text.Json.Serialization;

namespace Tenuki.Server.Http.Models;

[JsonPolymorphic(InferClosedTypePolymorphism = true)]
public closed record GameCommandConflictResponse
{
    public sealed record RevisionMismatch : GameCommandConflictResponse;

    public sealed record TimeExpired(long Revision) : GameCommandConflictResponse;
}
