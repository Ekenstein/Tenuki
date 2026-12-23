using System.Xml.Linq;

namespace Tenuki.Architecture.Tests;

internal static class ProjectExtensions
{
    public static IEnumerable<string> GetDeclaredProjectReferences(this Project project) =>
        XDocument
            .Load(project.ProjectFile)
            .Descendants("ProjectReference")
            .Select(x => (string)x.Attribute("Include")!)
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>();

    public static IEnumerable<string> GetUsedProjectReferences(this Project project) =>
        project.Assembly.GetReferencedAssemblies().Select(x => x.Name).OfType<string>();
}
