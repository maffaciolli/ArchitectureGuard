using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;

namespace ArchitectureGuard.Fluent;

public sealed class TypeConditionBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<(
        PredicateGroup Group,
        RuleDefinition<TypeDefinition> Rule
    )> conditions;
    private readonly PredicateGroup nextGroup;

    internal TypeConditionBuilder(
        string inputPath,
        IReadOnlyList<(PredicateGroup Group, RuleDefinition<TypeDefinition> Rule)> conditions,
        PredicateGroup nextGroup = PredicateGroup.And
    )
    {
        this.inputPath = inputPath;
        this.conditions = conditions;
        this.nextGroup = nextGroup;
    }

    public TypeConditionBuilder AreClasses() =>
        Add("AreClasses", "Type {Name} was not a class", x => x.Kind == TypeKind.Class);

    public TypeConditionBuilder AreInterfaces() =>
        Add("AreInterfaces", "Type {Name} was not an interface", x => x.Kind == TypeKind.Interface);

    public TypeConditionBuilder AreRecords() =>
        Add("AreRecords", "Type {Name} was not a record", x => x.Kind == TypeKind.Record);

    public TypeConditionBuilder AreRecordStructs() =>
        Add(
            "AreRecordStructs",
            "Type {Name} was not a record struct",
            x => x.Kind == TypeKind.RecordStruct
        );

    public TypeConditionBuilder AreInternal() =>
        Add("AreInternal", "Type {Name} was not internal", x => x.IsInternal);

    public TypeConditionBuilder ArePublic() =>
        Add("ArePublic", "Type {Name} was not public", x => x.IsPublic);

    public TypeConditionBuilder ResideInNamespace(string value) =>
        Add(
            "ResideInNamespace",
            $"Type {{Name}} did not reside in namespace {value}",
            x => x.Namespace == value
        );

    public TypeConditionBuilder ArePartial() =>
        Add("ArePartial", "Type {Name} was not partial", x => x.IsPartial);

    public TypeConditionBuilder AreNotPartial() =>
        Add("AreNotPartial", "Type {Name} was partial", x => !x.IsPartial);

    public TypeConditionBuilder And() => new(inputPath, conditions, PredicateGroup.And);

    public TypeConditionBuilder Or() => new(inputPath, conditions, PredicateGroup.Or);

    public TypeShouldBuilder Should() => new(inputPath, conditions);

    private TypeConditionBuilder Add(
        string ruleId,
        string message,
        System.Func<TypeDefinition, bool> predicate
    )
    {
        var next = conditions
            .Append((nextGroup, new RuleDefinition<TypeDefinition>(ruleId, message, predicate)))
            .ToList();
        return new TypeConditionBuilder(inputPath, next);
    }
}
