using System.IO;
using ArchitectureGuard.Fluent;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

public sealed class NamespaceRuleTests
{
    [Fact]
    public void File_scoped_namespaces_can_be_selected()
    {
        // Arrange

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreFileScoped()
            .Should()
            .HaveNameStartingWith("ArchitectureGuard.Fixtures")
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Project_entry_point_can_evaluate_namespace_rules()
    {
        // Arrange
        var projectPath = Path.Combine(
            Path.GetDirectoryName(FixturePaths.FixtureSolution)!,
            "ArchitectureGuard.Fixtures",
            "ArchitectureGuard.Fixtures.csproj"
        );

        // Act
        var result = Namespaces
            .FromProject(projectPath)
            .That()
            .AreBlockScoped()
            .Should()
            .HaveName("ArchitectureGuard.Fixtures.BlockScoped")
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeTrue();
    }
}
