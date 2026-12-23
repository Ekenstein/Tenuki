using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GoRulesGenerators
{
    public static Gen<GoRules> Any => Gen.Elements(Enum.GetValues<GoRules>());
}
