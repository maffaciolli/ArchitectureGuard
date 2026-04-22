namespace ArchitectureGuard.Core.Query;

public sealed record RuleDefinition<T>(
    string RuleId,
    string MessageTemplate,
    Func<T, bool> Predicate
);
