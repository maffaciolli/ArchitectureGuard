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
        var model = loadModel(query.InputPath);
        var all = entities.SelectAll(model);
        IEnumerable<T> current = all;

        foreach (var condition in query.Conditions)
        {
            current =
                condition.Group == PredicateGroup.And
                    ? current.Where(condition.Rule.Predicate)
                    : current.Concat(all.Where(condition.Rule.Predicate)).DistinctBy(entities.Key);
        }

        var evaluated = current.ToList();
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
}
