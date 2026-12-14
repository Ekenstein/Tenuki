using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameIdGenerators
{
    public static Gen<GameId> Any =>
        ArbMap.Default.GeneratorFor<Guid>().Select(guid => new GameId(guid));
}
