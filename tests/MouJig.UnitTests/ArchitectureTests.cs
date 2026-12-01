using System.Reflection;
using System.Xml.Linq;
using MouJig.Desktop;
using Xunit;

namespace MouJig.UnitTests;

public sealed class ArchitectureTests
{
    private static readonly string SourceDirectory = Path.Combine(FindSolutionDirectory(), "src");

    [Theory]
    [InlineData("MouJig.Core", "net10.0", false)]
    [InlineData("MouJig.Application", "net10.0", false, "MouJig.Core")]
    [InlineData("MouJig.Infrastructure.Windows", "net10.0-windows", false, "MouJig.Core", "MouJig.Application")]
    [InlineData("MouJig.Desktop", "net10.0-windows", true, "MouJig.Core", "MouJig.Application", "MouJig.Infrastructure.Windows")]
    public void ProductionProjectRespectsItsBoundary(
        string projectName,
        string targetFramework,
        bool usesWindowsForms,
        params string[] allowedDependencies)
    {
        string projectPath = GetProjectPath(projectName);
        XDocument project = XDocument.Load(projectPath);

        Assert.Equal(targetFramework, Assert.Single(project.Descendants("TargetFramework")).Value);
        if (usesWindowsForms)
        {
            Assert.Equal("true", Assert.Single(project.Descendants("UseWindowsForms")).Value);
        }
        else
        {
            Assert.Empty(project.Descendants("UseWindowsForms"));
        }

        Assert.Empty(project.Descendants("PackageReference"));
        Assert.Empty(project.Descendants("FrameworkReference"));

        string projectDirectory = Path.GetDirectoryName(projectPath)!;
        string[] allowedPaths = allowedDependencies.Select(GetProjectPath).ToArray();

        foreach (XElement reference in project.Descendants("ProjectReference"))
        {
            string? include = (string?)reference.Attribute("Include");
            Assert.False(string.IsNullOrWhiteSpace(include), $"{projectName} has a project reference without Include.");

            string dependencyPath = Path.GetFullPath(include, projectDirectory);
            Assert.True(
                allowedPaths.Contains(dependencyPath, StringComparer.OrdinalIgnoreCase),
                $"{projectName} cannot reference {include}.");
        }
    }

    [Fact]
    public void SolutionIncludesEverySourceProjectAndTheTestProject()
    {
        string solutionDirectory = FindSolutionDirectory();
        XDocument solution = XDocument.Load(Path.Combine(solutionDirectory, "MouJig.slnx"));

        string[] expectedPaths = Directory.EnumerateFiles(SourceDirectory, "*.csproj", SearchOption.AllDirectories)
            .Append(Path.Combine(solutionDirectory, "tests", "MouJig.UnitTests", "MouJig.UnitTests.csproj"))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        string[] solutionPaths = solution.Descendants("Project")
            .Select(project => Path.GetFullPath((string?)project.Attribute("Path") ?? string.Empty, solutionDirectory))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.Equal(expectedPaths, solutionPaths, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void DesktopDeclaresNoNativeImports()
    {
        MethodInfo[] imports = typeof(MainForm).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => (method.Attributes & MethodAttributes.PinvokeImpl) != 0)
            .ToArray();

        Assert.Empty(imports);
    }

    private static string GetProjectPath(string projectName) =>
        Path.Combine(SourceDirectory, projectName, $"{projectName}.csproj");

    private static string FindSolutionDirectory()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MouJig.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("The architecture tests must run from a MouJig checkout.");
    }
}
