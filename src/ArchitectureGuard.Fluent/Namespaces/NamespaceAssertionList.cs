using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// Comes after an assertion and offers only <c>And()</c>, <c>Or()</c> and <c>GetResult()</c>, so
/// two assertions need <c>And()</c> between them and <c>Or()</c> can't follow <c>Or()</c>.
/// </summary>
public sealed class NamespaceAssertionList
{
    private readonly string inputPath;
    private readonly IReadOnlyList<
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>
    > conditionGroups;
    private readonly IReadOnlyList<
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>
    > assertionGroups;

    internal NamespaceAssertionList(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<NamespaceDefinition>>> conditionGroups,
        IReadOnlyList<IReadOnlyList<RuleDefinition<NamespaceDefinition>>> assertionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
        this.assertionGroups = assertionGroups;
    }

    /// <summary>Joins the next assertion to the current group. AND binds tighter than OR.</summary>
    public NamespaceShouldBuilder And() => new(inputPath, conditionGroups, assertionGroups);

    /// <summary>Starts a new group of assertions. A namespace passes when any group holds.</summary>
    public NamespaceShouldBuilder Or() =>
        new(inputPath, conditionGroups, RuleGroups.StartGroup(assertionGroups));

    /// <summary>Loads the input and checks the assertions against every selected namespace.</summary>
    public RuleResult GetResult() =>
        ArchitectureQueryExecutor.Execute(
            new EntityQuery<NamespaceDefinition>(
                inputPath,
                ArchitectureModelLoader.GetSource(inputPath),
                conditionGroups,
                assertionGroups
            ),
            EntityDescriptors.Namespaces,
            ArchitectureModelCache.Shared.Get
        );
}
