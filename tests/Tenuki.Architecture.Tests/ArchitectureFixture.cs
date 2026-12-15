using ArchUnitNET.Loader;

namespace Tenuki.Architecture.Tests;

public static class ArchitectureFixture
{
    public static readonly System.Reflection.Assembly CommonsAssembly =
        System.Reflection.Assembly.Load("Tenuki.Commons");
    public static readonly System.Reflection.Assembly UtilsAssembly =
        System.Reflection.Assembly.Load("Tenuki.Utils");

    public static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            CommonsAssembly,
            System.Reflection.Assembly.Load("Tenuki.Protocol"),
            System.Reflection.Assembly.Load("Tenuki.Server"),
            System.Reflection.Assembly.Load("Tenuki.Services.Application"),
            System.Reflection.Assembly.Load("Tenuki.Services.Logic"),
            UtilsAssembly
        )
        .Build();
}
