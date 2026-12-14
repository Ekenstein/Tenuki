using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class PlayerColorGenerators
{
    public static Gen<PlayerColor> Any => Gen.Elements(Enum.GetValues<PlayerColor>());

    public static Gen<PlayerColor> Preferred(ColorPreference preference) =>
        preference switch
        {
            ColorPreference.OwnerTakesBlack => Gen.Constant(PlayerColor.Black),
            ColorPreference.OwnerTakesWhite => Gen.Constant(PlayerColor.White),
            ColorPreference.Random => Any,
            _ => throw new ArgumentOutOfRangeException(nameof(preference)),
        };
}
