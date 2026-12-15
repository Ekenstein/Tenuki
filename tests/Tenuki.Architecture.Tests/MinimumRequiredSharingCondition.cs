using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Conditions;

namespace Tenuki.Architecture.Tests;

internal sealed class MinimumRequiredSharingCondition(
    Func<ArchUnitNET.Domain.Architecture, IReadOnlySet<IType>> discoverTransportContracts,
    Func<IType, bool> isProductionType
) : ICondition<IType>
{
    public string Description => "reside as close as possible to their consumers";

    public bool CheckEmpty() => true;

    public IEnumerable<ConditionResult> Check(
        IEnumerable<IType> objects,
        ArchUnitNET.Domain.Architecture architecture
    )
    {
        var transportContracts = discoverTransportContracts(architecture);

        foreach (var type in objects)
        {
            if (transportContracts.Contains(type))
            {
                yield return new ConditionResult(
                    type,
                    true,
                    "The type is part of a transport contract."
                );

                continue;
            }

            var consumingAssemblies = type
                .BackwardsDependencies.Select(x => x.Origin)
                .Where(isProductionType)
                .Where(x => !x.Equals(type))
                .Select(x => x.Assembly)
                .Distinct()
                .ToArray();

            if (consumingAssemblies.Length == 1 && !consumingAssemblies[0].Equals(type.Assembly))
            {
                yield return new ConditionResult(
                    type,
                    false,
                    $"{type.FullName} should be moved to "
                        + $"{consumingAssemblies[0].Name}. "
                        + "Only consumed by that assembly."
                );

                continue;
            }

            yield return new ConditionResult(type, true);
        }
    }
}
