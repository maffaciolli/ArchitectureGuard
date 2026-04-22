using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Roslyn.Loading;
using ArchitectureGuard.Roslyn.Model;

namespace ArchitectureGuard.Fluent;

public sealed class NamespaceShouldBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<(
        PredicateGroup Group,
        RuleDefinition<NamespaceDefinition> Rule
    )> conditions;
    private readonly IReadOnlyList<RuleDefinition<NamespaceDefinition>> assertions;

    internal NamespaceShouldBuilder(
        string inputPath,
        IReadOnlyList<(PredicateGroup Group, RuleDefinition<NamespaceDefinition> Rule)> conditions,
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>? assertions = null
    )
    {
        this.inputPath = inputPath;
        this.conditions = conditions;
        this.assertions = assertions ?? [];
    }

    public NamespaceShouldBuilder HaveNameStartingWith(string prefix) =>
        AddAssertion(
            "HaveNameStartingWith",
            $"Namespace {{Name}} did not start with {prefix}",
            x => x.FullName.StartsWith(prefix)
        );

    public NamespaceShouldBuilder HaveName(string value) =>
        AddAssertion(
            "HaveName",
            $"Namespace {{Name}} did not equal {value}",
            x => x.FullName == value
        );

    public RuleResult GetResult()
    {
        var model = LoadModel(inputPath);
        IEnumerable<NamespaceDefinition> current = model.Namespaces;

        foreach (var condition in conditions)
        {
            current =
                condition.Group == PredicateGroup.And
                    ? current.Where(condition.Rule.Predicate)
                    : current
                        .Concat(model.Namespaces.Where(condition.Rule.Predicate))
                        .DistinctBy(x => x.FullName);
        }

        var evaluated = current.ToList();
        var failures = new List<Failure>();

        foreach (var entity in evaluated)
        {
            foreach (var assertion in assertions)
            {
                if (assertion.Predicate(entity))
                {
                    continue;
                }

                failures.Add(
                    new Failure(
                        "Namespace",
                        entity.FullName,
                        string.Join(",", entity.ProjectNames),
                        entity.DocumentPaths.FirstOrDefault(),
                        assertion.RuleId,
                        assertion.MessageTemplate.Replace("{Name}", entity.FullName)
                    )
                );
            }
        }

        return failures.Count == 0
            ? RuleResult.Success(evaluated.Count)
            : RuleResult.Failure(evaluated.Count, failures);
    }

    private static ArchitectureModel LoadModel(string inputPath)
    {
        var loader = new SolutionLoader();
        var builder = new ArchitectureModelBuilder();
        var extension = Path.GetExtension(inputPath);

        if (string.Equals(extension, ".csproj", System.StringComparison.OrdinalIgnoreCase))
        {
            var project = loader.OpenProjectAsync(inputPath).GetAwaiter().GetResult();
            return builder.BuildAsync(project.Solution).GetAwaiter().GetResult();
        }

        var solution = loader.OpenSolutionAsync(inputPath).GetAwaiter().GetResult();
        return builder.BuildAsync(solution).GetAwaiter().GetResult();
    }

    private NamespaceShouldBuilder AddAssertion(
        string ruleId,
        string message,
        System.Func<NamespaceDefinition, bool> predicate
    )
    {
        var next = assertions
            .Append(new RuleDefinition<NamespaceDefinition>(ruleId, message, predicate))
            .ToList();
        return new NamespaceShouldBuilder(inputPath, conditions, next);
    }
}
