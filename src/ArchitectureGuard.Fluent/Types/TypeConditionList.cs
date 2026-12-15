using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// Comes after a condition and offers only <c>And()</c>, <c>Or()</c> and <c>Should()</c>, so two
/// conditions need <c>And()</c> between them and <c>Or()</c> can't follow <c>Or()</c>.
/// </summary>
public sealed class TypeConditionList
{
    private readonly string inputPath;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups;

    internal TypeConditionList(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
    }

    /// <summary>Joins the next condition to the current group. AND binds tighter than OR.</summary>
    public TypeConditionBuilder And() => new(inputPath, conditionGroups);

    /// <summary>Starts a new group of conditions. A type is selected when any group matches.</summary>
    public TypeConditionBuilder Or() => new(inputPath, RuleGroups.StartGroup(conditionGroups));

    /// <summary>Ends the conditions. The assertions that follow apply to every selected type.</summary>
    public TypeShouldBuilder Should() =>
        new(inputPath, conditionGroups, RuleGroups.None<TypeDefinition>());
}
