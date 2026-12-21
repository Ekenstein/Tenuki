using System.ComponentModel.DataAnnotations;

namespace Tenuki.Server.Options;

internal sealed record BoundedRetryStrategyOptions
{
    [Range(0, int.MaxValue)]
    public int MaxRetries { get; init; } = 2;
}
