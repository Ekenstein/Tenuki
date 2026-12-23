namespace Tenuki.Architecture.Tests;

public sealed record Project(System.Reflection.Assembly Assembly, string ProjectFile)
{
    public string Name { get; } = Assembly.GetName().Name!;

    public override string ToString() => Name;
}
