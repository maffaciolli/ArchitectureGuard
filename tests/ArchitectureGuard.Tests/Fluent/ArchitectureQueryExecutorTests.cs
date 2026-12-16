using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

// Shows what the executor puts in a result and its failures, through GetResult on the fixture
// solution.
public sealed class ArchitectureQueryExecutorTests
{
    [Fact]
    public void Execute_reports_type_failures_with_type_details()
    {
        // Arrange
        // Of the five Hierarchy types, only HandlerBase doesn't end with Handler.

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace("ArchitectureGuard.Fixtures.Hierarchy")
            .Should()
            .HaveNameEndingWith("Handler")
            .GetResult();

        // Assert
        result.EvaluatedCount.ShouldBe(5);
        result
            .Failures.ShouldHaveSingleItem()
            .ShouldBe(
                new Failure(
                    "Type",
                    "HandlerBase",
                    Project,
                    FixtureSource("Hierarchy", "HandlerBase.cs"),
                    "HaveNameEndingWith",
                    "Type HandlerBase did not end with Handler"
                )
            );
    }

    [Fact]
    public void Execute_reports_namespace_failures_with_namespace_details()
    {
        // Arrange
        // A namespace failure points at the first of its files: Partials has two.

        // Act
        var result = Namespaces
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName(Partials)
            .Or()
            .HaveName(Models)
            .Should()
            .HaveName(Models)
            .GetResult();

        // Assert
        result.EvaluatedCount.ShouldBe(2);
        result
            .Failures.ShouldHaveSingleItem()
            .ShouldBe(
                new Failure(
                    "Namespace",
                    Partials,
                    Project,
                    FixtureSource("Partials", "PartialExample.Part1.cs"),
                    "HaveName",
                    $"Namespace {Partials} did not equal {Models}"
                )
            );
    }

    [Fact]
    public void Execute_appends_the_details_of_a_failed_assertion_to_its_message()
    {
        // Arrange
        // OrderReport uses Domain.Order and InfrastructureTools.SqlFormatter.
        const string dependencies = "ArchitectureGuard.Fixtures.Dependencies";

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("OrderReport")
            .Should()
            .NotHaveDependencyOn(dependencies)
            .GetResult();

        // Assert
        result
            .Failures.ShouldHaveSingleItem()
            .Message.ShouldBe(
                $"Type OrderReport depended on {dependencies}: {dependencies}.Domain.Order, "
                    + $"{dependencies}.InfrastructureTools.SqlFormatter"
            );
    }

    private const string Project = "ArchitectureGuard.Fixtures";
    private const string Partials = "ArchitectureGuard.Fixtures.Partials";
    private const string Models = "ArchitectureGuard.Fixtures.Models";

    private static string FixtureSource(params string[] path) =>
        Path.Combine([Path.GetDirectoryName(FixturePaths.FixtureSolution)!, Project, .. path]);
}
