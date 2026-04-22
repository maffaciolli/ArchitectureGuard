using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;

namespace ArchitectureGuard.Fluent.Execution;

internal sealed class ArchitectureQueryExecutor
{
    public RuleResult Execute(EntityQuery<TypeDefinition> query, ArchitectureContext context)
    {
        var model = context.LoadModel(query.InputPath);
        IEnumerable<TypeDefinition> current = model.Types;

        foreach (var condition in query.Conditions)
        {
            current =
                condition.Group == PredicateGroup.And
                    ? current.Where(condition.Rule.Predicate)
                    : current
                        .Concat(model.Types.Where(condition.Rule.Predicate))
                        .DistinctBy(x => x.Id);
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

                failures.Add(
                    new Failure(
                        "Type",
                        entity.Name,
                        entity.ProjectName,
                        entity.DocumentPath,
                        assertion.RuleId,
                        assertion.MessageTemplate.Replace("{Name}", entity.Name)
                    )
                );
            }
        }

        return failures.Count == 0
            ? RuleResult.Success(evaluated.Count)
            : RuleResult.Failure(evaluated.Count, failures);
    }
}
