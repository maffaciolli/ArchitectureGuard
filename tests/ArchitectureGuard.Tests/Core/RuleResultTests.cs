using ArchitectureGuard.Core.Results;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Core;

public sealed class RuleResultTests
{
    [Fact]
    public void CreateFailure_sets_summary_properties()
    {
        // Arrange
        var failures = new[]
        {
            new Failure(
                "Type",
                "InternalClass",
                "ArchitectureGuard.Fixtures",
                "InternalClass.cs",
                "HaveNameStartingWith",
                "Type name did not start with Internal"
            ),
        };
        const int evaluatedCount = 3;

        // Act
        var result = RuleResult.Failure(evaluatedCount, failures);

        // Assert
        result.IsSuccessful.ShouldBeFalse();
        result.EvaluatedCount.ShouldBe(evaluatedCount);
        result.FailureCount.ShouldBe(1);
    }
}
