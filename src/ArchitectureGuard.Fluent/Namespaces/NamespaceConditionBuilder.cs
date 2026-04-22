using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;

namespace ArchitectureGuard.Fluent;

public sealed class NamespaceConditionBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<(
        PredicateGroup Group,
        RuleDefinition<NamespaceDefinition> Rule
    )> conditions;
    private readonly PredicateGroup nextGroup;

    internal NamespaceConditionBuilder(
        string inputPath,
        IReadOnlyList<(PredicateGroup Group, RuleDefinition<NamespaceDefinition> Rule)> conditions,
        PredicateGroup nextGroup = PredicateGroup.And
    )
    {
        this.inputPath = inputPath;
        this.conditions = conditions;
        this.nextGroup = nextGroup;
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

    public NamespaceConditionBuilder And() => new(inputPath, conditions, PredicateGroup.And);

    public NamespaceConditionBuilder Or() => new(inputPath, conditions, PredicateGroup.Or);

    public NamespaceShouldBuilder Should() => new(inputPath, conditions);

    private NamespaceConditionBuilder Add(
        string ruleId,
        string message,
        System.Func<NamespaceDefinition, bool> predicate
    )
    {
        var next = conditions
            .Append(
                (nextGroup, new RuleDefinition<NamespaceDefinition>(ruleId, message, predicate))
            )
            .ToList();
        return new NamespaceConditionBuilder(inputPath, next);
    }
}
