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
    private readonly IReadOnlyList<
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>
    > conditionGroups;
    private readonly IReadOnlyList<RuleDefinition<NamespaceDefinition>> assertions;

    internal NamespaceShouldBuilder(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<NamespaceDefinition>>> conditionGroups,
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>? assertions = null
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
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
                conditionGroups,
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
        return new NamespaceShouldBuilder(inputPath, conditionGroups, next);
    }
}
