using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class ChallengeIdGenerators
{
    public static Gen<ChallengeId> Any =>
        ArbMap.Default.GeneratorFor<Guid>().Select(guid => new ChallengeId(guid));
}
