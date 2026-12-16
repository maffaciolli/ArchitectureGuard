using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

// Sealed fixtures: the class Hierarchy/AuditedOrderHandler, the record Models/UserRecord and
// Partials/PartialExample, declared sealed on only one of its two parts. Abstract fixtures: the
// class Hierarchy/HandlerBase and the record Dependencies/Domain/Order. Static fixtures:
// SqlFormatter, StringExtensions, RegexPatterns, and ClassicExtensions and BlockExtensions in
// DependencyKinds/Targets.cs. Should().HaveName(NoSuchName) fails every selected type, so the
// failures list exactly what the conditions selected.
public sealed class ModifierRuleTests
{
    [Fact]
    public void AreSealed_selects_only_classes_and_records_declared_sealed()
    {
        // Arrange
        // Roslyn reports structs (PlainStruct) and record structs (ValueId) as sealed; neither
        // they nor the static classes are selected.

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreSealed()
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        Selected(result).ShouldBe(SealedTypes, ignoreOrder: true);
    }

    [Fact]
    public void AreAbstract_selects_only_classes_and_records_declared_abstract()
    {
        // Arrange
        // Roslyn reports interfaces as abstract; neither they nor the static classes are
        // selected.

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreAbstract()
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        Selected(result).ShouldBe(AbstractTypes, ignoreOrder: true);
    }

    [Fact]
    public void AreStatic_selects_static_classes()
    {
        // Arrange
        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreStatic()
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        Selected(result).ShouldBe(StaticClasses, ignoreOrder: true);
    }

    [Fact]
    public void Not_conditions_select_every_type_the_positive_condition_does_not()
    {
        // Arrange
        var all = Selected(
            Types
                .FromSolution(FixturePaths.FixtureSolution)
                .Should()
                .HaveName(NoSuchName)
                .GetResult()
        );

        // Act
        var notSealed = Selected(
            Types
                .FromSolution(FixturePaths.FixtureSolution)
                .That()
                .AreNotSealed()
                .Should()
                .HaveName(NoSuchName)
                .GetResult()
        );
        var notAbstract = Selected(
            Types
                .FromSolution(FixturePaths.FixtureSolution)
                .That()
                .AreNotAbstract()
                .Should()
                .HaveName(NoSuchName)
                .GetResult()
        );
        var notStatic = Selected(
            Types
                .FromSolution(FixturePaths.FixtureSolution)
                .That()
                .AreNotStatic()
                .Should()
                .HaveName(NoSuchName)
                .GetResult()
        );

        // Assert
        notSealed.ShouldBe(all.Where(x => !SealedTypes.Contains(x)), ignoreOrder: true);
        notAbstract.ShouldBe(all.Where(x => !AbstractTypes.Contains(x)), ignoreOrder: true);
        notStatic.ShouldBe(all.Where(x => !StaticClasses.Contains(x)), ignoreOrder: true);
    }

    [Fact]
    public void Sealed_assertions_fail_types_declared_the_other_way()
    {
        // Arrange
        string[] expectedFailures =
        [
            "NotBeSealed: Type AuditedOrderHandler was sealed",
            "BeSealed: Type OrderHandler was not sealed",
            "BeSealed: Type PlainStruct was not sealed",
            "BeSealed: Type SqlFormatter was not sealed",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("AuditedOrderHandler")
            .Or()
            .HaveName("OrderHandler")
            .Or()
            .HaveName("PlainStruct")
            .Or()
            .HaveName("SqlFormatter")
            .Should()
            .BeSealed()
            .And()
            .NotBeSealed()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void Abstract_assertions_fail_types_declared_the_other_way()
    {
        // Arrange
        string[] expectedFailures =
        [
            "NotBeAbstract: Type HandlerBase was abstract",
            "BeAbstract: Type OrderHandler was not abstract",
            "BeAbstract: Type IHandler was not abstract",
            "BeAbstract: Type StringExtensions was not abstract",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("HandlerBase")
            .Or()
            .HaveName("OrderHandler")
            .Or()
            .HaveName("IHandler")
            .Or()
            .HaveName("StringExtensions")
            .Should()
            .BeAbstract()
            .And()
            .NotBeAbstract()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void Static_assertions_fail_types_declared_the_other_way()
    {
        // Arrange
        string[] expectedFailures =
        [
            "NotBeStatic: Type SqlFormatter was static",
            "BeStatic: Type AuditedOrderHandler was not static",
            "BeStatic: Type HandlerBase was not static",
            "BeStatic: Type ValueId was not static",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("SqlFormatter")
            .Or()
            .HaveName("AuditedOrderHandler")
            .Or()
            .HaveName("HandlerBase")
            .Or()
            .HaveName("ValueId")
            .Should()
            .BeStatic()
            .And()
            .NotBeStatic()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    private const string NoSuchName = "NoTypeHasThisName";

    private static readonly string[] SealedTypes =
    [
        "AuditedOrderHandler",
        "PartialExample",
        "UserRecord",
    ];

    private static readonly string[] AbstractTypes = ["HandlerBase", "Order"];

    private static readonly string[] StaticClasses =
    [
        "BlockExtensions",
        "ClassicExtensions",
        "RegexPatterns",
        "SqlFormatter",
        "StringExtensions",
    ];

    private static string[] Selected(RuleResult result) =>
        result.Failures.Select(x => x.EntityName).ToArray();

    private static IEnumerable<string> FailureLines(RuleResult result) =>
        result.Failures.Select(x => $"{x.RuleId}: {x.Message}");
}
