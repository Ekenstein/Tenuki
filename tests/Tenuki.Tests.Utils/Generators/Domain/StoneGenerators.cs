using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class StoneGenerators
{
    public static Gen<Stone> Reachable(GameSettings gameSettings) =>
        from point in PointGenerators.Reachable(gameSettings)
        from color in PlayerColorGenerators.Any
        select new Stone(color, point);
}
