using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// Comes after <c>That()</c>, <c>And()</c> or <c>Or()</c> and offers only conditions, so a
/// condition must come next. Each condition returns a <see cref="TypeConditionList"/>.
/// </summary>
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

    public TypeConditionList AreClasses() =>
        Add("AreClasses", "Type {Name} was not a class", x => x.Kind == TypeKind.Class);

    /// <summary>Selects plain structs. Record structs are selected by <see cref="AreRecordStructs"/>.</summary>
    public TypeConditionList AreStructs() =>
        Add("AreStructs", "Type {Name} was not a struct", x => x.Kind == TypeKind.Struct);

    public TypeConditionList AreInterfaces() =>
        Add("AreInterfaces", "Type {Name} was not an interface", x => x.Kind == TypeKind.Interface);

    public TypeConditionList AreRecords() =>
        Add("AreRecords", "Type {Name} was not a record", x => x.Kind == TypeKind.Record);

    public TypeConditionList AreRecordStructs() =>
        Add("AreRecordStructs", "Type {Name} was not a record struct", x =>
            x.Kind == TypeKind.RecordStruct
        );

    public TypeConditionList AreInternal() =>
        Add("AreInternal", "Type {Name} was not internal", x => x.IsInternal);

    public TypeConditionList ArePublic() =>
        Add("ArePublic", "Type {Name} was not public", x => x.IsPublic);

    public TypeConditionList ResideInNamespace(string value) =>
        Add("ResideInNamespace", $"Type {{Name}} did not reside in namespace {value}", x =>
            x.Namespace == value
        );

    public TypeConditionList ArePartial() =>
        Add("ArePartial", "Type {Name} was not partial", x => x.IsPartial);

    public TypeConditionList AreNotPartial() =>
        Add("AreNotPartial", "Type {Name} was partial", x => !x.IsPartial);

    /// <summary>Selects classes and records declared sealed. Static classes and structs are not.</summary>
    public TypeConditionList AreSealed() =>
        Add("AreSealed", "Type {Name} was not sealed", x => x.IsSealed);

    /// <summary>Selects every type that <see cref="AreSealed"/> doesn't.</summary>
    public TypeConditionList AreNotSealed() =>
        Add("AreNotSealed", "Type {Name} was sealed", x => !x.IsSealed);

    /// <summary>Selects classes and records declared abstract. Static classes and interfaces are not.</summary>
    public TypeConditionList AreAbstract() =>
        Add("AreAbstract", "Type {Name} was not abstract", x => x.IsAbstract);

    /// <summary>Selects every type that <see cref="AreAbstract"/> doesn't.</summary>
    public TypeConditionList AreNotAbstract() =>
        Add("AreNotAbstract", "Type {Name} was abstract", x => !x.IsAbstract);

    /// <summary>Selects static classes.</summary>
    public TypeConditionList AreStatic() =>
        Add("AreStatic", "Type {Name} was not static", x => x.IsStatic);

    /// <summary>Selects every type but static classes.</summary>
    public TypeConditionList AreNotStatic() =>
        Add("AreNotStatic", "Type {Name} was static", x => !x.IsStatic);

    /// <summary>Selects types whose name starts with <paramref name="prefix"/>.</summary>
    public TypeConditionList HaveNameStartingWith(string prefix) =>
        Add("HaveNameStartingWith", $"Type {{Name}} did not start with {prefix}", x =>
            x.Name.StartsWith(prefix)
        );

    /// <summary>Selects types whose name ends with <paramref name="suffix"/>.</summary>
    public TypeConditionList HaveNameEndingWith(string suffix) =>
        Add("HaveNameEndingWith", $"Type {{Name}} did not end with {suffix}", x =>
            x.Name.EndsWith(suffix)
        );

    /// <summary>Selects types named exactly <paramref name="name"/>.</summary>
    public TypeConditionList HaveName(string name) =>
        Add("HaveName", $"Type {{Name}} did not equal {name}", x => x.Name == name);

    /// <summary>
    /// Selects types whose source uses <paramref name="name"/>: a namespace, which covers its
    /// child namespaces, or a type's full name without type arguments, which covers its nested
    /// types. Whole names only, so <c>App.Data</c> matches <c>App.Data.Repository</c> but not
    /// <c>App.DataAccess.Repository</c>.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeConditionList HaveDependencyOn(string name) =>
        Add(TypeDependencyRules.HaveDependencyOn(name));

    /// <summary>
    /// Selects types whose source doesn't use <paramref name="name"/>, matched as in
    /// <see cref="HaveDependencyOn"/>.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeConditionList NotHaveDependencyOn(string name) =>
        Add(TypeDependencyRules.NotHaveDependencyOn(name));

    /// <summary>
    /// Selects classes, records and structs with <paramref name="name"/>, a class's full name
    /// without type arguments, anywhere in their base class chain: <c>App.HandlerBase</c> selects
    /// its subclasses and theirs. Interfaces are selected by <see cref="ImplementInterface"/>.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeConditionList Inherit(string name) => Add(TypeHierarchyRules.Inherit(name));

    /// <summary>
    /// Selects types that implement <paramref name="name"/>, an interface's full name without
    /// type arguments, also through a base type or another interface.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeConditionList ImplementInterface(string name) =>
        Add(TypeHierarchyRules.ImplementInterface(name));

    private TypeConditionList Add(
        string ruleId,
        string message,
        System.Func<TypeDefinition, bool> predicate
    ) => Add(new RuleDefinition<TypeDefinition>(ruleId, message, predicate));

    private TypeConditionList Add(RuleDefinition<TypeDefinition> condition) =>
        new(inputPath, RuleGroups.Add(conditionGroups, condition));
}
