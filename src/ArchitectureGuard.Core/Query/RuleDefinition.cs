namespace ArchitectureGuard.Core.Query;

/// <summary>One condition or assertion of a rule.</summary>
/// <param name="RuleId">The name of the fluent call that added it, such as <c>BePublic</c>.</param>
/// <param name="MessageTemplate">The failure message, with <c>{Name}</c> for the entity's name.</param>
/// <param name="Predicate">Whether an entity satisfies it.</param>
/// <param name="Details">
/// Optional. Says what made an entity fail, such as the dependencies that broke the rule. It is
/// appended to the message after a colon.
/// </param>
public sealed record RuleDefinition<T>(
    string RuleId,
    string MessageTemplate,
    Func<T, bool> Predicate,
    Func<T, string>? Details = null
);
