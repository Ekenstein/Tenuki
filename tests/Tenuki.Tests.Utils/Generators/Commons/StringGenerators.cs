using FsCheck.Fluent;

namespace Tenuki.Tests.Utils.Generators.Commons;

public static class StringGenerators
{
    public static readonly Gen<char> UppercaseChar = Gen.Choose('A', 'Z').Select(n => (char)n);
}
