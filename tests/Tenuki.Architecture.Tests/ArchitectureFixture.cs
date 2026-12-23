using System.Runtime.CompilerServices;
using ArchUnitNET.Loader;

namespace Tenuki.Architecture.Tests;

public static partial class ArchitectureFixture
{
    private static readonly string SolutionDirectory = GetSolutionDirectory();

    public static readonly Project CommonsProject = LoadProject("Tenuki.Commons");
    public static readonly Project UtilsProject = LoadProject("Tenuki.Utils");
    private static readonly Project ProcotolProject = LoadProject("Tenuki.Protocol");
    private static readonly Project ServerProject = LoadProject("Tenuki.Server");
    private static readonly Project ApplicationProject = LoadProject("Tenuki.Services.Application");
    private static readonly Project LogicProject = LoadProject("Tenuki.Services.Logic");

    public static readonly Project[] ProductionProjects =
    [
        CommonsProject,
        ProcotolProject,
        ServerProject,
        ApplicationProject,
        LogicProject,
        UtilsProject,
    ];

    public static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies([.. ProductionProjects.Select(x => x.Assembly)])
        .Build();

    private static Project LoadProject(string assemblyName) =>
        new(
            System.Reflection.Assembly.Load(assemblyName),
            Directory
                .EnumerateFiles(
                    SolutionDirectory,
                    $"{assemblyName}.csproj",
                    SearchOption.AllDirectories
                )
                .Single()
        );

    private static string GetSolutionDirectory([CallerFilePath] string sourceFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", ".."));
}
