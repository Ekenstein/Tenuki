using FsCheck.Fluent;
using Tenuki.Protocol;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class CommandIdGenerators
{
    public static Gen<CommandId> Any =>
        ArbMap.Default.GeneratorFor<Guid>().Select(guid => new CommandId(guid));
}
