using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

public sealed class TypeConditionBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups;

    internal TypeConditionBuilder(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
    }

    public TypeConditionBuilder AreClasses() =>
        Add("AreClasses", "Type {Name} was not a class", x => x.Kind == TypeKind.Class);

    /// <summary>Selects plain structs. Record structs are selected by <see cref="AreRecordStructs"/>.</summary>
    public TypeConditionBuilder AreStructs() =>
        Add("AreStructs", "Type {Name} was not a struct", x => x.Kind == TypeKind.Struct);

    public TypeConditionBuilder AreInterfaces() =>
        Add("AreInterfaces", "Type {Name} was not an interface", x => x.Kind == TypeKind.Interface);

    public TypeConditionBuilder AreRecords() =>
        Add("AreRecords", "Type {Name} was not a record", x => x.Kind == TypeKind.Record);

    public TypeConditionBuilder AreRecordStructs() =>
        Add("AreRecordStructs", "Type {Name} was not a record struct", x =>
            x.Kind == TypeKind.RecordStruct
        );

    public TypeConditionBuilder AreInternal() =>
        Add("AreInternal", "Type {Name} was not internal", x => x.IsInternal);

    public TypeConditionBuilder ArePublic() =>
        Add("ArePublic", "Type {Name} was not public", x => x.IsPublic);

    public TypeConditionBuilder ResideInNamespace(string value) =>
        Add("ResideInNamespace", $"Type {{Name}} did not reside in namespace {value}", x =>
            x.Namespace == value
        );

    public TypeConditionBuilder ArePartial() =>
        Add("ArePartial", "Type {Name} was not partial", x => x.IsPartial);

    public TypeConditionBuilder AreNotPartial() =>
        Add("AreNotPartial", "Type {Name} was partial", x => !x.IsPartial);

    /// <summary>Joins the next condition to the current group. AND binds tighter than OR.</summary>
    public TypeConditionBuilder And() => this;

    /// <summary>Starts a new group of conditions. A type is selected when any group matches.</summary>
    public TypeConditionBuilder Or() => new(inputPath, ConditionGroups.StartGroup(conditionGroups));

    public TypeShouldBuilder Should() => new(inputPath, conditionGroups);

    private TypeConditionBuilder Add(
        string ruleId,
        string message,
        System.Func<TypeDefinition, bool> predicate
    ) =>
        new(
            inputPath,
            ConditionGroups.Add(
                conditionGroups,
                new RuleDefinition<TypeDefinition>(ruleId, message, predicate)
            )
        );
}
