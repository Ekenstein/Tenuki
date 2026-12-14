using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;

namespace Tenuki.Architecture.Tests;

internal static class TransportContractDiscovery
{
    public static IReadOnlySet<IType> Discover(
        ArchUnitNET.Domain.Architecture architecture,
        Func<MethodMember, bool> isTransportMethod,
        Func<IType, bool> isTransportParameter,
        Func<IType, bool> isProductionType
    )
    {
        var roots = architecture
            .MethodMembers.Where(isTransportMethod)
            .SelectMany(method => GetSignatureTypes(method, isTransportParameter));

        var visited = new HashSet<IType>();
        var pending = new Queue<IType>(roots);

        while (pending.TryDequeue(out var type))
        {
            if (!isProductionType(type) || !visited.Add(type))
            {
                continue;
            }

            foreach (var dependency in GetContractDependencies(type))
            {
                pending.Enqueue(dependency);
            }
        }

        return visited;
    }

    private static IEnumerable<IType> GetSignatureTypes(
        MethodMember method,
        Func<IType, bool> isTransportParameter
    ) =>
        method
            .ParameterInstances.Where(x => isTransportParameter(x.Type))
            .Append(method.ReturnTypeInstance)
            .SelectMany(ExpandType);

    private static IEnumerable<IType> ExpandType(ITypeInstance<IType> instance)
    {
        yield return instance.Type;

        foreach (var argument in instance.GenericArguments)
        {
            foreach (var type in ExpandType(argument))
            {
                yield return type;
            }
        }
    }

    private static IEnumerable<IType> GetContractDependencies(IType type)
    {
        var propertyTypes = type
            .Members.OfType<PropertyMember>()
            .Where(x => x.GetterVisibility == Visibility.Public)
            .Where(x => x.IsStatic != true)
            .SelectMany(ExpandType);

        var baseTypes = type
            .Dependencies.OfType<InheritsBaseClassDependency>()
            .Select(x => x.Target);

        var derivedTypes = type
            .BackwardsDependencies.OfType<InheritsBaseClassDependency>()
            .Select(x => x.Origin);

        return propertyTypes.Concat(baseTypes).Concat(derivedTypes);
    }
}
