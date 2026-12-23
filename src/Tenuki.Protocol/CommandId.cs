using Tenuki.Commons;

namespace Tenuki.Protocol;

public sealed record CommandId(Guid Value) : Id<CommandId>(Value);
