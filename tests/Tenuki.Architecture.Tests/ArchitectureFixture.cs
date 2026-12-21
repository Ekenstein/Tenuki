using ArchUnitNET.Loader;

namespace Tenuki.Architecture.Tests;

public static class ArchitectureFixture
{
    public static readonly System.Reflection.Assembly CommonsAssembly =
        System.Reflection.Assembly.Load("Tenuki.Commons");
    public static readonly System.Reflection.Assembly UtilsAssembly =
        System.Reflection.Assembly.Load("Tenuki.Utils");
    private static readonly System.Reflection.Assembly ProtocolAssembly =
        System.Reflection.Assembly.Load("Tenuki.Protocol");
    private static readonly System.Reflection.Assembly ServerAssembly =
        System.Reflection.Assembly.Load("Tenuki.Server");
    private static readonly System.Reflection.Assembly ApplicationAssembly =
        System.Reflection.Assembly.Load("Tenuki.Services.Application");
    private static readonly System.Reflection.Assembly LogicAssembly =
        System.Reflection.Assembly.Load("Tenuki.Services.Logic");

    public static readonly System.Reflection.Assembly[] ProductionAssemblies =
    [
        CommonsAssembly,
        ProtocolAssembly,
        ServerAssembly,
        ApplicationAssembly,
        LogicAssembly,
        UtilsAssembly,
    ];

    public static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies(ProductionAssemblies)
        .Build();
}
