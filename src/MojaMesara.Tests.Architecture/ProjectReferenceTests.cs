using System.Xml.Linq;
using AwesomeAssertions;

namespace MojaMesara.Tests.Architecture;

/// <summary>
/// Layer boundaries checked on the project files, not on compiled metadata: the compiler drops
/// references a project does not use yet, so an assembly-based check passes vacuously on an empty layer.
/// </summary>
[Trait("Category", "Architecture")]
public sealed class ProjectReferenceTests
{
    private const string Domain = "MojaMesara.Domain";
    private const string Contracts = "MojaMesara.Contracts";
    private const string Application = "MojaMesara.Application";
    private const string Persistence = "MojaMesara.Infrastructure.Persistence";
    private const string HttpClients = "MojaMesara.Infrastructure.HttpClients";
    private const string Api = "MojaMesara.Api";
    private const string DbMigrator = "MojaMesara.DbMigrator";
    private const string Ui = "MojaMesara.UI";
    private const string UiHost = "MojaMesara.UI.Host";

    public static TheoryData<string, string[]> AllowedReferences => new()
    {
        { Domain, [] },
        { Contracts, [] },
        { Application, [Domain, Contracts] },
        { Persistence, [Application, Domain] },
        { HttpClients, [Contracts] },
        // UI.Host only so the API can serve the WebAssembly client from the same origin.
        { Api, [Application, Contracts, Persistence, UiHost] },
        { DbMigrator, [Persistence] },
        { Ui, [HttpClients, Contracts] },
        { UiHost, [Ui, HttpClients, Contracts] },
    };

    [Theory]
    [MemberData(nameof(AllowedReferences))]
    public void ProjectReferencesOnlyAllowedLayers(string project, string[] allowed)
    {
        var references = SolutionFiles.ProjectReferences(project);

        references.Should().BeSubsetOf(allowed, "{0} may reference only {1}", project, string.Join(", ", allowed));
    }

    [Fact]
    public void EverySourceProjectIsCoveredByTheReferenceRules()
    {
        var covered = AllowedReferences.Select(row => row.Data.Item1).ToArray();
        var sourceProjects = SolutionFiles.ProjectNames().Where(name => !name.Contains(".Tests.", StringComparison.Ordinal));

        sourceProjects.Should().BeSubsetOf(covered, "a new project needs an architect decision and a row in AllowedReferences");
    }

    [Fact]
    public void NoProjectReferencesAForbiddenPackage()
    {
        string[] forbidden = ["MediatR", "AutoMapper", "Moq", "FluentAssertions"];

        var offenders = SolutionFiles.ProjectNames()
            .SelectMany(project => SolutionFiles.PackageReferences(project).Select(package => (project, package)))
            .Concat(SolutionFiles.CentralPackageVersions().Select(package => ("Directory.Packages.props", package)))
            .Where(entry => forbidden.Any(f => entry.Item2.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
            .Select(entry => $"{entry.Item1}: {entry.Item2}");

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void PackageReferencesCarryNoVersion()
    {
        var offenders = SolutionFiles.ProjectNames()
            .Where(project => SolutionFiles.Load(project).Descendants("PackageReference").Any(e => e.Attribute("Version") is not null));

        offenders.Should().BeEmpty("versions live only in Directory.Packages.props");
    }
}

internal static class SolutionFiles
{
    private static readonly Lazy<DirectoryInfo> SrcRoot = new(FindSrcRoot);

    public static IEnumerable<string> ProjectNames() =>
        SrcRoot.Value.EnumerateFiles("*.csproj", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file))
            .Select(file => Path.GetFileNameWithoutExtension(file.Name));

    public static XDocument Load(string project) =>
        XDocument.Load(Path.Combine(SrcRoot.Value.FullName, project, project + ".csproj"));

    public static string[] ProjectReferences(string project) =>
        [.. Load(project).Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value.Replace('\\', '/')))];

    public static string[] PackageReferences(string project) =>
        [.. Load(project).Descendants("PackageReference").Select(e => e.Attribute("Include")!.Value)];

    public static string[] CentralPackageVersions() =>
        [.. XDocument.Load(Path.Combine(SrcRoot.Value.FullName, "Directory.Packages.props"))
            .Descendants("PackageVersion").Select(e => e.Attribute("Include")!.Value)];

    private static bool IsBuildOutput(FileInfo file) =>
        file.FullName.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj");

    private static DirectoryInfo FindSrcRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MojaMesara.slnx")))
            {
                return dir;
            }
        }

        throw new InvalidOperationException("MojaMesara.slnx not found above the test output folder.");
    }
}
