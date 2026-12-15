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
public sealed class TypeAssertionList
{
    private readonly string inputPath;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> assertionGroups;

    internal TypeAssertionList(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> assertionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
        this.assertionGroups = assertionGroups;
    }

    /// <summary>Joins the next assertion to the current group. AND binds tighter than OR.</summary>
    public TypeShouldBuilder And() => new(inputPath, conditionGroups, assertionGroups);

    /// <summary>Starts a new group of assertions. A type passes when any group holds.</summary>
    public TypeShouldBuilder Or() =>
        new(inputPath, conditionGroups, RuleGroups.StartGroup(assertionGroups));

    /// <summary>Loads the input and checks the assertions against every selected type.</summary>
    public RuleResult GetResult() =>
        ArchitectureQueryExecutor.Execute(
            new EntityQuery<TypeDefinition>(
                inputPath,
                ArchitectureModelLoader.GetSource(inputPath),
                conditionGroups,
                assertionGroups
            ),
            EntityDescriptors.Types,
            ArchitectureModelCache.Shared.Get
        );
}
