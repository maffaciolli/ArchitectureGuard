using System.Collections.Generic;
using System.Linq;

namespace ArchitectureGuard.Core.Results;

public sealed record RuleResult(
    bool IsSuccessful,
    int EvaluatedCount,
    int FailureCount,
    IReadOnlyList<Failure> Failures
)
{
    public static RuleResult Success(int evaluatedCount) => new(true, evaluatedCount, 0, []);

    public static RuleResult Failure(int evaluatedCount, IEnumerable<Failure> failures)
    {
        var items = failures.ToList();
        return new RuleResult(false, evaluatedCount, items.Count, items);
    }
}
