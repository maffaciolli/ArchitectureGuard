using System;
using System.IO;
using System.Linq;
using ArchitectureGuard.Roslyn.Loading;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Loading;

public sealed class SolutionLoaderTests
{
    [Fact]
    public async Task OpenSolutionAsync_loads_fixture_solution()
    {
        // Arrange
        var loader = new SolutionLoader();

        // Act
        var solution = await loader.OpenSolutionAsync(
            FixturePaths.FixtureSolution,
            TestContext.Current.CancellationToken
        );

        // Assert
        var project = solution.Projects.Single(p => p.Name == "ArchitectureGuard.Fixtures");

        var documentNames = project
            .Documents.Where(document =>
                document.FilePath is not null
                && !document.FilePath.Contains(
                    $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .Select(document => Path.GetFileName(document.FilePath))
            .ToArray();

        project.Name.ShouldBe("ArchitectureGuard.Fixtures");
        documentNames.ShouldBe(
            [
                "BlockScopedType.cs",
                "FileScopedType.cs",
                "InternalClass.cs",
                "InternalService.cs",
                "PlainStruct.cs",
                "PublicContract.cs",
                "RegexPatterns.cs",
                "StringExtensions.cs",
                "UserRecord.cs",
                "ValueId.cs",
                "PartialExample.Part1.cs",
                "PartialExample.Part2.cs",
            ],
            ignoreOrder: true
        );
    }

    [Fact]
    public async Task OpenSolutionAsync_loads_projects_nested_in_slnx_folders()
    {
        // Arrange
        var loader = new SolutionLoader();

        // Act
        var solution = await loader.OpenSolutionAsync(
            FixturePaths.FixtureSolutionWithFolders,
            TestContext.Current.CancellationToken
        );

        // Assert
        solution.Projects.Select(project => project.Name).ShouldBe(["ArchitectureGuard.Fixtures"]);
    }

    [Fact]
    public async Task OpenProjectAsync_loads_fixture_project()
    {
        // Arrange
        var loader = new SolutionLoader();
        var projectPath = Path.Combine(
            Path.GetDirectoryName(FixturePaths.FixtureSolution)!,
            "ArchitectureGuard.Fixtures",
            "ArchitectureGuard.Fixtures.csproj"
        );

        // Act
        var project = await loader.OpenProjectAsync(
            projectPath,
            TestContext.Current.CancellationToken
        );

        // Assert
        project.Name.ShouldBe("ArchitectureGuard.Fixtures");
    }
}
