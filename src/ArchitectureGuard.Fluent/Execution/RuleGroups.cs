using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Query;

namespace ArchitectureGuard.Fluent.Execution;

/// <summary>
/// Records <c>That()</c> conditions as <see cref="EntityQuery{T}.ConditionGroups"/> and
/// <c>Should()</c> assertions as <see cref="EntityQuery{T}.AssertionGroups"/>: a rule joins the
/// last group, <c>Or()</c> starts a new one, and <c>And()</c> leaves them as they are.
/// <see cref="ArchitectureQueryExecutor"/> validates and evaluates the groups.
/// </summary>
internal static class RuleGroups
{
    public static IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> None<T>() =>
        [
            [],
        ];

    public static IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> Add<T>(
        IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> groups,
        RuleDefinition<T> rule
    ) => [.. groups.Take(groups.Count - 1), [.. groups[^1], rule]];

    public static IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> StartGroup<T>(
        IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> groups
    ) => [.. groups, []];
}
