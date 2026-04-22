namespace ArchitectureGuard.Core.Query;

public sealed record EntityQuery<T>(
    string InputPath,
    EntitySource Source,
    IReadOnlyList<(PredicateGroup Group, RuleDefinition<T> Rule)> Conditions,
    IReadOnlyList<RuleDefinition<T>> Assertions
);
