using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class PointGenerators
{
    public static Gen<Point> Reachable(GameSettings settings) =>
        from x in Gen.Choose(0, settings.BoardSize - 1)
        from y in Gen.Choose(0, settings.BoardSize - 1)
        select new Point(x, y);

    public static Gen<Point> Any =>
        from x in Gen.Choose(1, 19)
        from y in Gen.Choose(1, 19)
        select new Point(x, y);
}
