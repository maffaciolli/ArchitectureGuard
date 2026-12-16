using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent;
using ArchitectureGuard.Roslyn.Loading;
using ArchitectureGuard.Roslyn.Model;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

public sealed class TypeRuleTests
{
    [Fact]
    public void Internal_classes_can_be_required_to_start_with_Internal()
    {
        // Arrange

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreClasses()
            .And()
            .AreInternal()
            .Should()
            .HaveNameStartingWith("Internal")
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Internal_interfaces_fail_name_assertion_when_the_prefix_is_missing()
    {
        // Arrange
        const string missingPrefix = "IInternal";
        const string expectedEntityName = "InternalService";

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreInterfaces()
            .And()
            .AreInternal()
            .Should()
            .HaveNameStartingWith(missingPrefix)
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeFalse();
        result.Failures.ShouldContain(x => x.EntityName == expectedEntityName);
    }

    [Fact]
    public void And_binds_tighter_than_Or()
    {
        // Arrange
        string[] classesOrInternalInterfaces =
        [
            "InternalClass",
            "AuditedOrderHandler",
            "BlockScopedType",
            "FileScopedType",
            "HandlerBase",
            "OrderHandler",
            "OrderReport",
            "OrderService",
            "PartialExample",
            "RegexPatterns",
            "SqlFormatter",
            "SqlRepository",
            "StringExtensions",
            // DependencyKinds
            "Base",
            "BlockExtensions",
            "BodyUser",
            "Caught",
            "ClassicExtensions",
            "Computed",
            "Created",
            "DeclarationUser",
            "Declared",
            "Element",
            "FieldValue",
            "GeneratedFileUser",
            "Helper",
            "Inferred",
            "Initial",
            "Inner",
            "LambdaParameter",
            "Limits",
            "LocalParameter",
            "MarkerAttribute",
            "Matched",
            "Outer",
            "TypeOfTarget",
            "UsedByFirstPart",
            "UsedByInner",
            "UsedBySecondPart",
            // GenericHierarchy
            "Repo",
            "Repository",
            "Root",
            "InternalService",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreClasses()
            .Or()
            .AreInterfaces()
            .And()
            .AreInternal()
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result
            .Failures.Select(x => x.EntityName)
            .ShouldBe(classesOrInternalInterfaces, ignoreOrder: true);
    }

    [Fact]
    public void AreClasses_does_not_select_structs()
    {
        // Arrange
        const string structName = "PlainStruct";

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreClasses()
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldNotContain(structName);
    }

    [Fact]
    public void AreStructs_selects_plain_structs_only()
    {
        // Arrange
        string[] plainStructs = ["PlainStruct"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreStructs()
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldBe(plainStructs, ignoreOrder: true);
    }

    [Fact]
    public void Kind_assertions_tell_structs_records_and_record_structs_apart()
    {
        // Arrange
        string[] expectedFailures =
        [
            "BeStructs: Type UserRecord was not a struct",
            "BeStructs: Type ValueId was not a struct",
            "BeRecords: Type PlainStruct was not a record",
            "BeRecords: Type ValueId was not a record",
            "BeRecordStructs: Type PlainStruct was not a record struct",
            "BeRecordStructs: Type UserRecord was not a record struct",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(ModelsNamespace)
            .Should()
            .BeStructs()
            .And()
            .BeRecords()
            .And()
            .BeRecordStructs()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void Kind_assertions_tell_classes_and_interfaces_apart()
    {
        // Arrange
        string[] expectedFailures =
        [
            "BeClasses: Type InternalService was not a class",
            "BeClasses: Type PublicContract was not a class",
            "BeInterfaces: Type InternalClass was not an interface",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(RootNamespace)
            .Should()
            .BeClasses()
            .And()
            .BeInterfaces()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void Accessibility_assertions_fail_types_with_the_other_accessibility()
    {
        // Arrange
        string[] expectedFailures =
        [
            "BePublic: Type InternalClass was not public",
            "BePublic: Type InternalService was not public",
            "BeInternal: Type PublicContract was not internal",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(RootNamespace)
            .Should()
            .BePublic()
            .And()
            .BeInternal()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void Partial_assertions_fail_types_declared_the_other_way()
    {
        // Arrange
        string[] expectedFailures =
        [
            "BePartial: Type FileScopedType was not partial",
            "NotBePartial: Type PartialExample was partial",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(RootNamespace + ".Partials")
            .Or()
            .ResideInNamespace(RootNamespace + ".FileScoped")
            .Should()
            .BePartial()
            .And()
            .NotBePartial()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public void And_binds_tighter_than_Or_after_Should()
    {
        // Arrange
        // InternalClass passes the first group and PublicContract the second. InternalService
        // fails BeClasses in the first and BePublic in the second; it passed BeInterfaces, so
        // that is not listed. If OR bound tighter, InternalClass would fail BePublic.
        string[] expectedFailures =
        [
            "BeClasses: Type InternalService was not a class",
            "BePublic: Type InternalService was not public",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .ResideInNamespace(RootNamespace)
            .Should()
            .BeClasses()
            .Or()
            .BeInterfaces()
            .And()
            .BePublic()
            .GetResult();

        // Assert
        FailureLines(result).ShouldBe(expectedFailures, ignoreOrder: true);
    }

    [Fact]
    public async Task No_conditions_select_every_type()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var solution = await new SolutionLoader().OpenSolutionAsync(
            FixturePaths.FixtureSolution,
            cancellationToken
        );
        var model = await new ArchitectureModelBuilder().BuildAsync(solution, cancellationToken);

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.EvaluatedCount.ShouldBe(model.Types.Count);
        result
            .Failures.Select(x => x.EntityName)
            .ShouldBe(model.Types.Select(x => x.Name), ignoreOrder: true);
    }

    [Fact]
    public void HaveNameStartingWith_selects_types_with_the_prefix()
    {
        // Arrange
        // InternalClass and InternalService are the only types whose name starts with Internal.
        const int internalPrefixedTypes = 2;

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveNameStartingWith("Internal")
            .Should()
            .BeInternal()
            .GetResult();

        // Assert
        result.IsSuccessful.ShouldBeTrue();
        result.EvaluatedCount.ShouldBe(internalPrefixedTypes);
    }

    [Fact]
    public void HaveNameEndingWith_selects_types_with_the_suffix()
    {
        // Arrange
        // BlockScopedType and FileScopedType are the only types whose name ends with Type, and
        // only BlockScopedType is outside the FileScoped namespace.
        const int typeSuffixedTypes = 2;
        string[] expectedFailures =
        [
            "ResideInNamespace: Type BlockScopedType did not reside in namespace "
                + RootNamespace
                + ".FileScoped",
        ];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveNameEndingWith("Type")
            .Should()
            .ResideInNamespace(RootNamespace + ".FileScoped")
            .GetResult();

        // Assert
        result.EvaluatedCount.ShouldBe(typeSuffixedTypes);
        FailureLines(result).ShouldBe(expectedFailures);
    }

    [Fact]
    public void HaveName_selects_only_the_type_with_that_exact_name()
    {
        // Arrange
        string[] plainStruct = ["PlainStruct"];

        // Act
        var result = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .HaveName("PlainStruct")
            .Should()
            .HaveName(NoSuchName)
            .GetResult();

        // Assert
        result.Failures.Select(x => x.EntityName).ShouldBe(plainStruct);
    }

    // A name no fixture type has: HaveName(NoSuchName) fails every selected type, so the
    // failures list exactly what the conditions selected.
    private const string NoSuchName = "NoTypeHasThisName";

    private const string RootNamespace = "ArchitectureGuard.Fixtures";

    // Holds one struct (PlainStruct), one record (UserRecord) and one record struct (ValueId).
    private const string ModelsNamespace = RootNamespace + ".Models";

    // Every failure as "RuleId: Message", so one rule with several assertions checks which
    // assertion failed for which type. A type missing from the list passed that assertion.
    private static IEnumerable<string> FailureLines(RuleResult result) =>
        result.Failures.Select(x => $"{x.RuleId}: {x.Message}");
}
