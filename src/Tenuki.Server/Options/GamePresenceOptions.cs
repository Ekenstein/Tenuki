namespace Tenuki.Server.Options;

internal sealed record GamePresenceOptions
{
    public TimedBackgroundServiceOptions BackgroundService { get; init; } =
        new() { DelayInMs = 1000L };
}
