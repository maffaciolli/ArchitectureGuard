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

    [Fact]
    public void And_binds_tighter_than_Or()
    {
        // Arrange
        string[] blockScopedOrFileScopedModels =
        [
            "ArchitectureGuard.Fixtures.BlockScoped",
            "ArchitectureGuard.Fixtures.Models",
        ];

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreBlockScoped()
            .Or()
            .AreFileScoped()
            .And()
            .HaveName("ArchitectureGuard.Fixtures.Models")
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result
            .Failures.Select(x => x.EntityName)
            .ShouldBe(blockScopedOrFileScopedModels, ignoreOrder: true);
    }

    [Fact]
    public void Or_after_Should_passes_a_namespace_that_satisfies_either_group()
    {
        // Arrange
        const string models = "ArchitectureGuard.Fixtures.Models";
        const string blockScoped = "ArchitectureGuard.Fixtures.BlockScoped";
        const string fileScoped = "ArchitectureGuard.Fixtures.FileScoped";
        string[] expectedFailures =
        [
            $"HaveName: Namespace {fileScoped} did not equal {models}",
            $"HaveNameStartingWith: Namespace {fileScoped} did not start with {blockScoped}",
        ];

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName(models)
            .Or()
            .HaveName(blockScoped)
            .Or()
            .HaveName(fileScoped)
            .Should()
            .HaveName(models)
            .Or()
            .HaveNameStartingWith(blockScoped)
            .GetResult();

        // Assert
        result
            .Failures.Select(x => $"{x.RuleId}: {x.Message}")
            .ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void BeFileScoped_passes_a_file_scoped_namespace()
    {
        // Arrange

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("ArchitectureGuard.Fixtures.FileScoped")
            .Should()
            .BeFileScoped()
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeTrue();
        result.EvaluatedCount.ShouldBe(1);
    }

    [Fact]
    public void BeFileScoped_fails_the_block_scoped_namespace()
    {
        // Arrange
        string[] expectedFailures =
        [
            "BeFileScoped: Namespace ArchitectureGuard.Fixtures.BlockScoped was not file-scoped",
        ];

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .Should()
            .BeFileScoped()
            .GetResult();

        // Assert
        result.Failures.Select(x => $"{x.RuleId}: {x.Message}").ShouldBe(expectedFailures);
    }

    [Fact]
    public void BeBlockScoped_passes_the_block_scoped_namespace()
    {
        // Arrange

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("ArchitectureGuard.Fixtures.BlockScoped")
            .Should()
            .BeBlockScoped()
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeTrue();
        result.EvaluatedCount.ShouldBe(1);
    }

    [Fact]
    public void BeBlockScoped_fails_every_file_scoped_namespace()
    {
        // Arrange
        string[] fileScopedNamespaces =
        [
            "ArchitectureGuard.Fixtures",
            "ArchitectureGuard.Fixtures.Dependencies.Domain",
            "ArchitectureGuard.Fixtures.Dependencies.Infrastructure",
            "ArchitectureGuard.Fixtures.Dependencies.InfrastructureTools",
            "ArchitectureGuard.Fixtures.DependencyKinds",
            "ArchitectureGuard.Fixtures.Extensions",
            "ArchitectureGuard.Fixtures.FileScoped",
            "ArchitectureGuard.Fixtures.GeneratedFiles",
            "ArchitectureGuard.Fixtures.GenericHierarchy",
            "ArchitectureGuard.Fixtures.Generators",
            "ArchitectureGuard.Fixtures.Hierarchy",
            "ArchitectureGuard.Fixtures.Models",
            "ArchitectureGuard.Fixtures.Partials",
        ];

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .Should()
            .BeBlockScoped()
            .GetResult();

        // Assert
        result
            .Failures.Select(x => $"{x.RuleId}: {x.Message}")
            .ShouldBe(
                fileScopedNamespaces.Select(name =>
                    $"BeBlockScoped: Namespace {name} was not block-scoped"
                ),
                ignoreOrder: true
            );
    }

    // A name no fixture namespace has: HaveName(NoSuchName) fails every selected namespace,
    // so the failures list exactly what the conditions selected.
    private const string NoSuchName = "NoNamespaceHasThisName";
}
