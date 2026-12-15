using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent.Execution;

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

    public RuleResult GetResult() =>
        ArchitectureQueryExecutor.Execute(
            new EntityQuery<NamespaceDefinition>(
                inputPath,
                ArchitectureModelLoader.GetSource(inputPath),
                conditions,
                assertions
            ),
            EntityDescriptors.Namespaces,
            ArchitectureModelLoader.Load
        );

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
