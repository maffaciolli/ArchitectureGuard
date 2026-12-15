namespace ArchitectureGuard.Core.Query;

/// <summary>A rule: which entities it applies to and what must hold for each of them.</summary>
/// <param name="InputPath">The .sln, .slnx or .csproj file the rule loads.</param>
/// <param name="Source">Whether <paramref name="InputPath"/> is a solution or a project.</param>
/// <param name="ConditionGroups">
/// The <c>That()</c> conditions as an OR of AND groups, so AND binds tighter than OR: an entity
/// is selected when it satisfies every condition in at least one group. Each <c>Or()</c> starts
/// a new group. An empty list, or a single empty group, selects every entity.
/// </param>
/// <param name="AssertionGroups">
/// The <c>Should()</c> assertions, grouped the same way: a selected entity passes when it
/// satisfies every assertion in at least one group. An empty list, or a single empty group,
/// passes every entity.
/// </param>
public sealed record EntityQuery<T>(
    string InputPath,
    EntitySource Source,
    IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> ConditionGroups,
    IReadOnlyList<IReadOnlyList<RuleDefinition<T>>> AssertionGroups
);
