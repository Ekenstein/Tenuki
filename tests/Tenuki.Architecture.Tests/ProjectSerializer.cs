using System.Diagnostics.CodeAnalysis;
using Tenuki.Architecture.Tests;
using Xunit.Sdk;

[assembly: RegisterXunitSerializer(typeof(ProjectSerializer), typeof(Project))]

namespace Tenuki.Architecture.Tests;

public sealed class ProjectSerializer : IXunitSerializer
{
    public bool IsSerializable(
        Type type,
        object? value,
        [NotNullWhen(false)] out string? failureReason
    )
    {
        if (type == typeof(Project))
        {
            failureReason = null;
            return true;
        }

        failureReason = $"Unsupported type '{type}'.";
        return false;
    }

    public string Serialize(object value) => ((Project)value).Name;

    public object Deserialize(Type type, string serializedValue) =>
        ArchitectureFixture.ProductionProjects.Single(x => x.Name == serializedValue);
}
