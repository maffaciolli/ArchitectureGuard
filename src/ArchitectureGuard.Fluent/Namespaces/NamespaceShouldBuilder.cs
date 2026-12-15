using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// Comes after <c>Should()</c>, <c>And()</c> or <c>Or()</c> and offers only assertions, so an
/// assertion must come next. Each assertion returns a <see cref="NamespaceAssertionList"/>.
/// </summary>
public sealed class NamespaceShouldBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>
    > conditionGroups;
    private readonly IReadOnlyList<
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>
    > assertionGroups;

    internal NamespaceShouldBuilder(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<NamespaceDefinition>>> conditionGroups,
        IReadOnlyList<IReadOnlyList<RuleDefinition<NamespaceDefinition>>> assertionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
        this.assertionGroups = assertionGroups;
    }

    public NamespaceAssertionList HaveNameStartingWith(string prefix) =>
        AddAssertion("HaveNameStartingWith", $"Namespace {{Name}} did not start with {prefix}", x =>
            x.FullName.StartsWith(prefix)
        );

    public NamespaceAssertionList HaveName(string value) =>
        AddAssertion("HaveName", $"Namespace {{Name}} did not equal {value}", x =>
            x.FullName == value
        );

    private NamespaceAssertionList AddAssertion(
        string ruleId,
        string message,
        System.Func<NamespaceDefinition, bool> predicate
    ) =>
        new(
            inputPath,
            conditionGroups,
            RuleGroups.Add(
                assertionGroups,
                new RuleDefinition<NamespaceDefinition>(ruleId, message, predicate)
            )
        );
}
