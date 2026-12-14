namespace Tenuki.Server.Options;

internal sealed record IncomingMessageRecoveryOptions
{
    public long MinIdleTimeInMs { get; init; } = 60_000L;
    public int MaxNumberOfIterations { get; init; } = 10;
    public int BatchSize { get; init; } = 100;
    public TimedBackgroundServiceOptions BackgroundService { get; init; } =
        new() { DelayInMs = 15_000L };
}
