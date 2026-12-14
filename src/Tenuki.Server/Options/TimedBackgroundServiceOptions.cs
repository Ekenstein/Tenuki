namespace Tenuki.Server.Options;

internal sealed record TimedBackgroundServiceOptions
{
    public long DelayInMs { get; init; } = 1000L;
}
