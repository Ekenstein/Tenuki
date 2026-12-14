namespace Tenuki.Server.Options;

internal sealed record IncomingMessageDispatchOptions
{
    public TimedBackgroundServiceOptions BackgroundService { get; init; } =
        new() { DelayInMs = 50L };
}
