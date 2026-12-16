using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

// The fixtures in Dependencies/: OrderService uses Infrastructure.SqlRepository, OrderReport uses
// InfrastructureTools.SqlFormatter, Order uses neither, and SqlRepository uses Domain.Order.
public sealed class DependencyRuleTests
{
    [Fact]
    public void NotHaveDependencyOn_fails_types_that_use_the_namespace_and_lists_what_they_use()
    {
        // Arrange
        // OrderReport passes: InfrastructureTools is a different namespace, not a child of
        // Infrastructure, though its name starts with it.
        string[] expectedFailures =
        [
            $"NotHaveDependencyOn: Type OrderService depended on {Infrastructure}: {SqlRepository}",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(Domain)
            .Should()
            .NotHaveDependencyOn(Infrastructure)
            .GetResult();

        // Assert
        result.EvaluatedCount.ShouldBe(3);
        FailureLines(result).ShouldBe(expectedFailures);
    }

    [Fact]
    public void HaveDependencyOn_fails_types_that_do_not_use_the_namespace()
    {
        // Arrange
        string[] expectedFailures =
        [
            $"HaveDependencyOn: Type Order did not depend on {InfrastructureTools}",
            $"HaveDependencyOn: Type OrderService did not depend on {InfrastructureTools}",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(Domain)
            .Should()
            .HaveDependencyOn(InfrastructureTools)
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void HaveDependencyOn_selects_types_that_use_the_namespace_but_not_the_type_itself()
    {
        // Arrange
        // Order is in Domain too, but a type doesn't depend on itself.
        string[] domainUsers = ["OrderReport", "OrderService", "SqlRepository"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveDependencyOn(Domain)
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldBe(domainUsers, ignoreOrder: true);
    }

    [Fact]
    public void HaveDependencyOn_accepts_a_type_name()
    {
        // Arrange
        string[] repositoryUsers = ["OrderService"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveDependencyOn(SqlRepository)
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldBe(repositoryUsers);
    }

    [Fact]
    public void NotHaveDependencyOn_selects_types_that_do_not_use_the_namespace()
    {
        // Arrange
        string[] domainTypesWithoutInfrastructure = ["Order", "OrderReport"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(Domain)
            .And()
            .NotHaveDependencyOn(Infrastructure)
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result
            .Failures.Select(x => x.EntityName)
            .ShouldBe(domainTypesWithoutInfrastructure, ignoreOrder: true);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Dependency_rules_reject_a_blank_name(string name)
    {
        // Arrange
        var rule = Types.FromSolution(FixturePaths.FixtureSolution);
        Action[] calls =
        [
            () => rule.That().HaveDependencyOn(name),
            () => rule.That().NotHaveDependencyOn(name),
            () => rule.Should().HaveDependencyOn(name),
            () => rule.Should().NotHaveDependencyOn(name),
        ];

        // Act
        var exceptions = calls.Select(call => Record.Exception(call)).ToArray();

        // Assert
        exceptions.ShouldAllBe(x => x is ArgumentException);
    }

    private const string RootNamespace = "ArchitectureGuard.Fixtures.Dependencies";
    private const string Domain = RootNamespace + ".Domain";
    private const string Infrastructure = RootNamespace + ".Infrastructure";
    private const string InfrastructureTools = RootNamespace + ".InfrastructureTools";
    private const string SqlRepository = Infrastructure + ".SqlRepository";

    // A name no fixture type has: HaveName(NoSuchName) fails every selected type, so the
    // failures list exactly what the conditions selected.
    private const string NoSuchName = "NoTypeHasThisName";

    private static IEnumerable<string> FailureLines(RuleResult result) =>
        result.Failures.Select(x => $"{x.RuleId}: {x.Message}");
}
