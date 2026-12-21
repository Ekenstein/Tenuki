using System.Collections.Immutable;

namespace Tenuki.Server.Messaging;

internal sealed record OutgoingMessageBatch<TId>(
    ImmutableList<OutgoingMessage> Messages,
    ImmutableList<TId> SourceIds
);
