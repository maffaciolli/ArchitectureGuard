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
    public void Or_without_a_condition_after_it_throws()
    {
        // Arrange
        var rule = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreFileScoped()
            .Or()
            .Should()
            .HaveName(NoSuchName);

        // Act
        var act = () => rule.GetResult();

        // Assert
        act.ShouldThrow<InvalidOperationException>()
            .Message.ShouldContain("Or() has no condition after it");
    }

    // A name no fixture namespace has: HaveName(NoSuchName) fails every selected namespace,
    // so the failures list exactly what the conditions selected.
    private const string NoSuchName = "NoNamespaceHasThisName";
}
