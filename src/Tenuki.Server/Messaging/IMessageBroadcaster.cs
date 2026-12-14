namespace Tenuki.Server.Messaging;

internal interface IMessageBroadcaster<in TMessage>
{
    Task BroadcastAsync(TMessage message, CancellationToken cancellationToken);
}
