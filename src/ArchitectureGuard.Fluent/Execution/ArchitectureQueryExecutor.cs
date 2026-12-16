using System;
using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;

namespace ArchitectureGuard.Fluent.Execution;

/// <summary>Evaluates type and namespace rules. The only place rule semantics live.</summary>
/// <remarks>
/// The fluent types only let <c>Or()</c> sit between two rules, so the groups it receives are
/// never empty, except for the single empty condition group of a rule with no <c>That()</c>.
/// </remarks>
internal static class ArchitectureQueryExecutor
{
    public static RuleResult Execute<T>(
        EntityQuery<T> query,
        EntityDescriptor<T> entities,
        Func<string, ArchitectureModel> loadModel
    )
    {
        var model = loadModel(query.InputPath);
        var evaluated = entities
            .SelectAll(model)
            .Where(entity => IsSelected(entity, query.ConditionGroups))
            .ToList();
        var failures = new List<Failure>();

        foreach (var entity in evaluated)
        {
            var failedByGroup = query
                .AssertionGroups.Select(group =>
                    group.Where(assertion => !assertion.Predicate(entity)).ToList()
                )
                .ToList();

            // The entity passes when one group has no failed assertion. Otherwise every failed
            // assertion is reported, from every group; without Or() that is one group.
            if (failedByGroup.Any(failed => failed.Count == 0))
            {
                continue;
            }

            var name = entities.Name(entity);
            foreach (var assertion in failedByGroup.SelectMany(failed => failed))
            {
                var message = assertion.MessageTemplate.Replace("{Name}", name);
                if (assertion.Details is { } details)
                {
                    message += ": " + details(entity);
                }

                failures.Add(
                    new Failure(
                        entities.Kind,
                        name,
                        entities.ProjectName(entity),
                        entities.DocumentPath(entity),
                        assertion.RuleId,
                        message
                    )
                );
            }
        }

        return failures.Count == 0
            ? RuleResult.Success(evaluated.Count)
            : RuleResult.Failure(evaluated.Count, failures);
    }

    // AND binds tighter than OR: an entity is selected when it satisfies every condition in at
    // least one group. A single empty group (no conditions) selects everything, and so does an
    // empty list.
    private static bool IsSelected<T>(
        T entity,
        IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> groups
    ) =>
        groups.Count == 0
        || groups.Any(group => group.All(condition => condition.Predicate(entity)));
}
