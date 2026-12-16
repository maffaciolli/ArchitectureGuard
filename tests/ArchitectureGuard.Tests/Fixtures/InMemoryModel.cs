using System.IO;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Roslyn.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace ArchitectureGuard.Tests.Fixtures;

/// <summary>
/// Builds the model from in-memory sources in an AdhocWorkspace, without MSBuild, so a test can
/// show the code next to what the model makes of it.
/// </summary>
internal static class InMemoryModel
{
    // Only names documents: a *.g.cs name is skipped as generated, as on disk.
    private static readonly string ProjectFolder = Path.Combine(Path.GetTempPath(), "App");

    public static async Task<ArchitectureModel> BuildAsync(
        params (string Name, string Source)[] documents
    )
    {
        using var workspace = new AdhocWorkspace();
        var project = workspace.AddProject(
            ProjectInfo.Create(
                ProjectId.CreateNewId(),
                VersionStamp.Default,
                "App",
                "App",
                LanguageNames.CSharp,
                compilationOptions: new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary
                ),
                parseOptions: new CSharpParseOptions(LanguageVersion.Latest),
                metadataReferences: FrameworkReferences()
            )
        );
        foreach (var (name, source) in documents)
        {
            project = project
                .AddDocument(name, source, filePath: Path.Combine(ProjectFolder, name))
                .Project;
        }

        return await new ArchitectureModelBuilder().BuildAsync(
            project.Solution,
            TestContext.Current.CancellationToken
        );
    }

    // The test host's trusted platform assemblies, which include the framework.
    private static IEnumerable<MetadataReference> FrameworkReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
}
