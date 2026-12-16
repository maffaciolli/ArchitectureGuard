using System.Collections.Generic;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// Comes after <c>Should()</c>, <c>And()</c> or <c>Or()</c> and offers only assertions, so an
/// assertion must come next. Each assertion returns a <see cref="TypeAssertionList"/>.
/// </summary>
public sealed class TypeShouldBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> assertionGroups;

    internal TypeShouldBuilder(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> assertionGroups
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
        this.assertionGroups = assertionGroups;
    }

    public TypeAssertionList HaveNameStartingWith(string prefix) =>
        AddAssertion("HaveNameStartingWith", $"Type {{Name}} did not start with {prefix}", x =>
            x.Name.StartsWith(prefix)
        );

    public TypeAssertionList HaveNameEndingWith(string suffix) =>
        AddAssertion("HaveNameEndingWith", $"Type {{Name}} did not end with {suffix}", x =>
            x.Name.EndsWith(suffix)
        );

    public TypeAssertionList HaveName(string name) =>
        AddAssertion("HaveName", $"Type {{Name}} did not equal {name}", x => x.Name == name);

    public TypeAssertionList ResideInNamespace(string value) =>
        AddAssertion("ResideInNamespace", $"Type {{Name}} did not reside in namespace {value}", x =>
            x.Namespace == value
        );

    /// <summary>Requires a class. Records fail; <see cref="BeRecords"/> requires those.</summary>
    public TypeAssertionList BeClasses() =>
        AddAssertion("BeClasses", "Type {Name} was not a class", x => x.Kind == TypeKind.Class);

    /// <summary>Requires a plain struct. Record structs fail; <see cref="BeRecordStructs"/> requires those.</summary>
    public TypeAssertionList BeStructs() =>
        AddAssertion("BeStructs", "Type {Name} was not a struct", x => x.Kind == TypeKind.Struct);

    /// <summary>Requires an interface.</summary>
    public TypeAssertionList BeInterfaces() =>
        AddAssertion("BeInterfaces", "Type {Name} was not an interface", x =>
            x.Kind == TypeKind.Interface
        );

    /// <summary>Requires a record class. Record structs fail; <see cref="BeRecordStructs"/> requires those.</summary>
    public TypeAssertionList BeRecords() =>
        AddAssertion("BeRecords", "Type {Name} was not a record", x => x.Kind == TypeKind.Record);

    /// <summary>Requires a record struct.</summary>
    public TypeAssertionList BeRecordStructs() =>
        AddAssertion("BeRecordStructs", "Type {Name} was not a record struct", x =>
            x.Kind == TypeKind.RecordStruct
        );

    /// <summary>Requires internal accessibility.</summary>
    public TypeAssertionList BeInternal() =>
        AddAssertion("BeInternal", "Type {Name} was not internal", x => x.IsInternal);

    /// <summary>Requires public accessibility.</summary>
    public TypeAssertionList BePublic() =>
        AddAssertion("BePublic", "Type {Name} was not public", x => x.IsPublic);

    /// <summary>Requires the type to be declared partial.</summary>
    public TypeAssertionList BePartial() =>
        AddAssertion("BePartial", "Type {Name} was not partial", x => x.IsPartial);

    /// <summary>Requires the type not to be declared partial.</summary>
    public TypeAssertionList NotBePartial() =>
        AddAssertion("NotBePartial", "Type {Name} was partial", x => !x.IsPartial);

    /// <summary>Requires a class or record declared sealed. Static classes and structs fail.</summary>
    public TypeAssertionList BeSealed() =>
        AddAssertion("BeSealed", "Type {Name} was not sealed", x => x.IsSealed);

    /// <summary>Requires the type not to pass <see cref="BeSealed"/>.</summary>
    public TypeAssertionList NotBeSealed() =>
        AddAssertion("NotBeSealed", "Type {Name} was sealed", x => !x.IsSealed);

    /// <summary>Requires a class or record declared abstract. Static classes and interfaces fail.</summary>
    public TypeAssertionList BeAbstract() =>
        AddAssertion("BeAbstract", "Type {Name} was not abstract", x => x.IsAbstract);

    /// <summary>Requires the type not to pass <see cref="BeAbstract"/>.</summary>
    public TypeAssertionList NotBeAbstract() =>
        AddAssertion("NotBeAbstract", "Type {Name} was abstract", x => !x.IsAbstract);

    /// <summary>Requires a static class.</summary>
    public TypeAssertionList BeStatic() =>
        AddAssertion("BeStatic", "Type {Name} was not static", x => x.IsStatic);

    /// <summary>Requires the type not to be a static class.</summary>
    public TypeAssertionList NotBeStatic() =>
        AddAssertion("NotBeStatic", "Type {Name} was static", x => !x.IsStatic);

    /// <summary>
    /// Requires the type's source to use <paramref name="name"/>: a namespace, which covers its
    /// child namespaces, or a type's full name without type arguments, which covers its nested
    /// types. Whole names only, so <c>App.Data</c> matches <c>App.Data.Repository</c> but not
    /// <c>App.DataAccess.Repository</c>.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeAssertionList HaveDependencyOn(string name) =>
        AddAssertion(TypeDependencyRules.HaveDependencyOn(name));

    /// <summary>
    /// Requires the type's source not to use <paramref name="name"/>, matched as in
    /// <see cref="HaveDependencyOn"/>. A failure lists the dependencies that matched.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeAssertionList NotHaveDependencyOn(string name) =>
        AddAssertion(TypeDependencyRules.NotHaveDependencyOn(name));

    /// <summary>
    /// Requires <paramref name="name"/>, a class's full name without type arguments, anywhere in
    /// the type's base class chain. An interface fails; <see cref="ImplementInterface"/> checks
    /// interfaces.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeAssertionList Inherit(string name) => AddAssertion(TypeHierarchyRules.Inherit(name));

    /// <summary>
    /// Requires the type to implement <paramref name="name"/>, an interface's full name without
    /// type arguments, also through a base type or another interface.
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is null or blank.</exception>
    public TypeAssertionList ImplementInterface(string name) =>
        AddAssertion(TypeHierarchyRules.ImplementInterface(name));

    private TypeAssertionList AddAssertion(
        string ruleId,
        string message,
        System.Func<TypeDefinition, bool> predicate
    ) => AddAssertion(new RuleDefinition<TypeDefinition>(ruleId, message, predicate));

    private TypeAssertionList AddAssertion(RuleDefinition<TypeDefinition> assertion) =>
        new(inputPath, conditionGroups, RuleGroups.Add(assertionGroups, assertion));
}
