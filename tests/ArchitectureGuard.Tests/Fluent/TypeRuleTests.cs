using ArchitectureGuard.Fluent;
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
}
