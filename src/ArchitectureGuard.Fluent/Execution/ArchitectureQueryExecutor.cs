using System;
using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;

namespace ArchitectureGuard.Fluent.Execution;

/// <summary>Evaluates type and namespace rules. The only place rule semantics live.</summary>
internal static class ArchitectureQueryExecutor
{
    public static RuleResult Execute<T>(
        EntityQuery<T> query,
        EntityDescriptor<T> entities,
        Func<string, ArchitectureModel> loadModel
    )
    {
        ThrowIfAnyGroupIsEmpty(query.ConditionGroups, entities.Kind);

        var model = loadModel(query.InputPath);
        var evaluated = entities
            .SelectAll(model)
            .Where(entity => IsSelected(entity, query.ConditionGroups))
            .ToList();
        var failures = new List<Failure>();

        foreach (var entity in evaluated)
        {
            foreach (var assertion in query.Assertions)
            {
                if (assertion.Predicate(entity))
                {
                    continue;
                }

                var name = entities.Name(entity);
                failures.Add(
                    new Failure(
                        entities.Kind,
                        name,
                        entities.ProjectName(entity),
                        entities.DocumentPath(entity),
                        assertion.RuleId,
                        assertion.MessageTemplate.Replace("{Name}", name)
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

    // An empty group next to other groups comes from an Or() with nothing on one side. It would
    // select every entity, which is NetArchTest's silent behavior, so reject it before loading.
    private static void ThrowIfAnyGroupIsEmpty<T>(
        IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> groups,
        string entityKind
    )
    {
        if (groups.Count < 2)
        {
            return;
        }

        for (var index = 0; index < groups.Count; index++)
        {
            if (groups[index].Count > 0)
            {
                continue;
            }

            var problem =
                index == 0 ? "Or() has no condition before it"
                : index == groups.Count - 1 ? "Or() has no condition after it"
                : "two Or() calls have no condition between them";

            throw new InvalidOperationException(
                $"Invalid {entityKind.ToLowerInvariant()} rule: {problem}. "
                    + "Each Or() must sit between two conditions."
            );
        }
    }
}
