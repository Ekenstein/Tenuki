namespace Tenuki.Server.Options;

public sealed record IncomingMessageDispatchOptions
{
    public TimedBackgroundServiceOptions BackgroundService { get; init; } =
        new() { DelayInMs = 50L };
}
