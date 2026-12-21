using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class ColorPreferenceGenerators
{
    public static Gen<ColorPreference> Any => Gen.Elements(Enum.GetValues<ColorPreference>());

    public static Arbitrary<ColorPreference> AnyArbitrary => Arb.From(Any);
}
