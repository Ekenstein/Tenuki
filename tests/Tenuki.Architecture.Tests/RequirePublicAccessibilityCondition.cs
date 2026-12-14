using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Conditions;

namespace Tenuki.Architecture.Tests;

internal sealed class RequirePublicAccessibilityCondition(
    Func<ArchUnitNET.Domain.Architecture, IReadOnlySet<IType>> discoverTransportContracts,
    Func<IType, bool> isProductionType
) : ICondition<IType>
{
    public string Description => "be public only when required";

    public IEnumerable<ConditionResult> Check(
        IEnumerable<IType> objects,
        ArchUnitNET.Domain.Architecture architecture
    )
    {
        var transportContracts = discoverTransportContracts(architecture);
        foreach (var type in objects)
        {
            var referencingTypes = type
                .BackwardsDependencies.Select(x => x.Origin)
                .Where(x => !x.Equals(type))
                .Where(isProductionType)
                .Distinct()
                .ToArray();

            var (visiblity, reason) = DetermineVisibility(
                type,
                referencingTypes,
                transportContracts.Contains(type)
            );
            yield return new ConditionResult(
                type,
                IsVisibilityValid(type.Visibility, visiblity),
                $"{type.FullName} is {type.Visibility} but should be {visiblity}. {reason}"
            );
        }
    }

    private static (Visibility visibility, string reason) DetermineVisibility(
        IType type,
        IType[] referencingTypes,
        bool isTransportContract
    )
    {
        if (isTransportContract)
        {
            return (Visibility.Public, "The type is part of a transport contract.");
        }

        var externalReferences = referencingTypes
            .Where(x => !x.Assembly.Equals(type.Assembly))
            .ToArray();

        if (externalReferences.Length > 0)
        {
            return (
                Visibility.Public,
                $"Referenced by {string.Join(", ", externalReferences.Select(x => x.FullName))}."
            );
        }

        return (Visibility.Internal, "No external references found.");
    }

    private static bool IsVisibilityValid(Visibility actual, Visibility required) =>
        required switch
        {
            Visibility.Public => actual == Visibility.Public,
            Visibility.Internal => actual is Visibility.Internal or Visibility.Private,
            _ => actual == required,
        };

    public bool CheckEmpty() => true;
}
