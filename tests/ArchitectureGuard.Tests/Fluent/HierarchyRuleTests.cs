using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

// The fixtures in Hierarchy/: ICommandHandler extends IHandler, HandlerBase implements
// ICommandHandler, OrderHandler inherits HandlerBase and AuditedOrderHandler inherits OrderHandler.
public sealed class HierarchyRuleTests
{
    [Fact]
    public void Inherit_selects_subclasses_at_any_depth()
    {
        // Arrange
        string[] subclasses = ["AuditedOrderHandler", "OrderHandler"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .Inherit(HandlerBase)
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldBe(subclasses, ignoreOrder: true);
    }

    [Fact]
    public void Inherit_fails_a_class_that_is_not_below_the_base()
    {
        // Arrange
        string[] expectedFailures = [$"Inherit: Type HandlerBase did not inherit {HandlerBase}"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(Hierarchy)
            .And()
            .AreClasses()
            .Should()
            .Inherit(HandlerBase)
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures);
    }

    [Fact]
    public void ImplementInterface_counts_interfaces_from_base_types_and_other_interfaces()
    {
        // Arrange
        // Only IHandler itself fails: ICommandHandler extends it, HandlerBase implements it
        // through ICommandHandler, and the handlers below HandlerBase through their base class.
        string[] expectedFailures =
        [
            $"ImplementInterface: Type IHandler did not implement {IHandler}",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(Hierarchy)
            .Should()
            .ImplementInterface(IHandler)
            .GetResult();

        // Assert
        result.EvaluatedCount.ShouldBe(5);
        FailureLines(result).ShouldBe(expectedFailures);
    }

    [Fact]
    public void ImplementInterface_selects_types_that_implement_the_interface()
    {
        // Arrange
        string[] commandHandlers = ["AuditedOrderHandler", "HandlerBase", "OrderHandler"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ImplementInterface(Hierarchy + ".ICommandHandler")
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldBe(commandHandlers, ignoreOrder: true);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Hierarchy_rules_reject_a_blank_name(string name)
    {
        // Arrange
        var rule = Types.FromSolution(FixturePaths.FixtureSolution);
        Action[] calls =
        [
            () => rule.That().Inherit(name),
            () => rule.That().ImplementInterface(name),
            () => rule.Should().Inherit(name),
            () => rule.Should().ImplementInterface(name),
        ];

        // Act
        var exceptions = calls.Select(call => Record.Exception(call)).ToArray();

        // Assert
        exceptions.ShouldAllBe(x => x is ArgumentException);
    }

    private const string Hierarchy = "ArchitectureGuard.Fixtures.Hierarchy";
    private const string HandlerBase = Hierarchy + ".HandlerBase";
    private const string IHandler = Hierarchy + ".IHandler";

    // A name no fixture type has: HaveName(NoSuchName) fails every selected type, so the
    // failures list exactly what the conditions selected.
    private const string NoSuchName = "NoTypeHasThisName";

    private static IEnumerable<string> FailureLines(RuleResult result) =>
        result.Failures.Select(x => $"{x.RuleId}: {x.Message}");
}
