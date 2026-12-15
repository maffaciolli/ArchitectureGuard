using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// Comes after <c>That()</c>, <c>And()</c> or <c>Or()</c> and offers only conditions, so a
/// condition must come next. Each condition returns a <see cref="NamespaceConditionList"/>.
/// </summary>
public sealed class NamespaceConditionBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<
        IReadOnlyList<RuleDefinition<NamespaceDefinition>>
    > conditionGroups;

    internal NamespaceConditionBuilder(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<NamespaceDefinition>>> conditionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
    }

    public NamespaceConditionList AreFileScoped() =>
        Add("AreFileScoped", "Namespace {Name} was not file-scoped", x =>
            x.Form == NamespaceForm.FileScoped
        );

    public NamespaceConditionList AreBlockScoped() =>
        Add("AreBlockScoped", "Namespace {Name} was not block-scoped", x =>
            x.Form == NamespaceForm.BlockScoped
        );

    public NamespaceConditionList HaveName(string value) =>
        Add("HaveName", $"Namespace {{Name}} did not equal {value}", x => x.FullName == value);

    public NamespaceConditionList StartWith(string value) =>
        Add("StartWith", $"Namespace {{Name}} did not start with {value}", x =>
            x.FullName.StartsWith(value)
        );

    private NamespaceConditionList Add(
        string ruleId,
        string message,
        System.Func<NamespaceDefinition, bool> predicate
    ) =>
        new(
            inputPath,
            RuleGroups.Add(
                conditionGroups,
                new RuleDefinition<NamespaceDefinition>(ruleId, message, predicate)
            )
        );
}
