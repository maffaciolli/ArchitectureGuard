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
            "BlockScopedType",
            "FileScopedType",
            "PartialExample",
            "StringExtensions",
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
            .That()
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
    public void Or_without_a_condition_after_it_throws()
    {
        // Arrange
        var rule = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreClasses()
            .Or()
            .Should()
            .HaveName(NoSuchName);

        // Act
        var act = () => rule.GetResult();

        // Assert
        act.ShouldThrow<InvalidOperationException>()
            .Message.ShouldContain("Or() has no condition after it");
    }

    [Fact]
    public void Two_Or_calls_in_a_row_throw()
    {
        // Arrange
        var rule = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .AreClasses()
            .Or()
            .Or()
            .AreInterfaces()
            .Should()
            .HaveName(NoSuchName);

        // Act
        var act = () => rule.GetResult();

        // Assert
        act.ShouldThrow<InvalidOperationException>()
            .Message.ShouldContain("no condition between them");
    }

    [Fact]
    public void Or_without_a_condition_before_it_throws()
    {
        // Arrange
        var rule = Types
            .FromSolution(FixturePaths.FixtureSolution)
            .That()
            .Or()
            .AreClasses()
            .Should()
            .HaveName(NoSuchName);

        // Act
        var act = () => rule.GetResult();

        // Assert
        act.ShouldThrow<InvalidOperationException>()
            .Message.ShouldContain("Or() has no condition before it");
    }

    // A name no fixture type has: HaveName(NoSuchName) fails every selected type, so the
    // failures list exactly what the conditions selected.
    private const string NoSuchName = "NoTypeHasThisName";
}
