using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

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

    public NamespaceConditionBuilder AreFileScoped() =>
        Add(
            "AreFileScoped",
            "Namespace {Name} was not file-scoped",
            x => x.Form == NamespaceForm.FileScoped
        );

    public NamespaceConditionBuilder AreBlockScoped() =>
        Add(
            "AreBlockScoped",
            "Namespace {Name} was not block-scoped",
            x => x.Form == NamespaceForm.BlockScoped
        );

    public NamespaceConditionBuilder HaveName(string value) =>
        Add("HaveName", $"Namespace {{Name}} did not equal {value}", x => x.FullName == value);

    public NamespaceConditionBuilder StartWith(string value) =>
        Add(
            "StartWith",
            $"Namespace {{Name}} did not start with {value}",
            x => x.FullName.StartsWith(value)
        );

    /// <summary>Joins the next condition to the current group. AND binds tighter than OR.</summary>
    public NamespaceConditionBuilder And() => this;

    /// <summary>Starts a new group of conditions. A namespace is selected when any group matches.</summary>
    public NamespaceConditionBuilder Or() =>
        new(inputPath, ConditionGroups.StartGroup(conditionGroups));

    public NamespaceShouldBuilder Should() => new(inputPath, conditionGroups);

    private NamespaceConditionBuilder Add(
        string ruleId,
        string message,
        System.Func<NamespaceDefinition, bool> predicate
    ) =>
        new(
            inputPath,
            ConditionGroups.Add(
                conditionGroups,
                new RuleDefinition<NamespaceDefinition>(ruleId, message, predicate)
            )
        );
}
