using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

public sealed class TypeShouldBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups;
    private readonly IReadOnlyList<RuleDefinition<TypeDefinition>> assertions;

    internal TypeShouldBuilder(
        string inputPath,
        IReadOnlyList<IReadOnlyList<RuleDefinition<TypeDefinition>>> conditionGroups,
        IReadOnlyList<RuleDefinition<TypeDefinition>>? assertions = null
    )
    {
        this.inputPath = inputPath;
        this.conditionGroups = conditionGroups;
        this.assertions = assertions ?? [];
    }

    public TypeShouldBuilder HaveNameStartingWith(string prefix) =>
        AddAssertion("HaveNameStartingWith", $"Type {{Name}} did not start with {prefix}", x =>
            x.Name.StartsWith(prefix)
        );

    public TypeShouldBuilder HaveNameEndingWith(string suffix) =>
        AddAssertion("HaveNameEndingWith", $"Type {{Name}} did not end with {suffix}", x =>
            x.Name.EndsWith(suffix)
        );

    public TypeShouldBuilder HaveName(string name) =>
        AddAssertion("HaveName", $"Type {{Name}} did not equal {name}", x => x.Name == name);

    public TypeShouldBuilder ResideInNamespace(string value) =>
        AddAssertion("ResideInNamespace", $"Type {{Name}} did not reside in namespace {value}", x =>
            x.Namespace == value
        );

    /// <summary>Requires a class. Records fail; <see cref="BeRecords"/> requires those.</summary>
    public TypeShouldBuilder BeClasses() =>
        AddAssertion("BeClasses", "Type {Name} was not a class", x => x.Kind == TypeKind.Class);

    /// <summary>Requires a plain struct. Record structs fail; <see cref="BeRecordStructs"/> requires those.</summary>
    public TypeShouldBuilder BeStructs() =>
        AddAssertion("BeStructs", "Type {Name} was not a struct", x => x.Kind == TypeKind.Struct);

    /// <summary>Requires an interface.</summary>
    public TypeShouldBuilder BeInterfaces() =>
        AddAssertion("BeInterfaces", "Type {Name} was not an interface", x =>
            x.Kind == TypeKind.Interface
        );

    /// <summary>Requires a record class. Record structs fail; <see cref="BeRecordStructs"/> requires those.</summary>
    public TypeShouldBuilder BeRecords() =>
        AddAssertion("BeRecords", "Type {Name} was not a record", x => x.Kind == TypeKind.Record);

    /// <summary>Requires a record struct.</summary>
    public TypeShouldBuilder BeRecordStructs() =>
        AddAssertion("BeRecordStructs", "Type {Name} was not a record struct", x =>
            x.Kind == TypeKind.RecordStruct
        );

    /// <summary>Requires internal accessibility.</summary>
    public TypeShouldBuilder BeInternal() =>
        AddAssertion("BeInternal", "Type {Name} was not internal", x => x.IsInternal);

    /// <summary>Requires public accessibility.</summary>
    public TypeShouldBuilder BePublic() =>
        AddAssertion("BePublic", "Type {Name} was not public", x => x.IsPublic);

    /// <summary>Requires the type to be declared partial.</summary>
    public TypeShouldBuilder BePartial() =>
        AddAssertion("BePartial", "Type {Name} was not partial", x => x.IsPartial);

    /// <summary>Requires the type not to be declared partial.</summary>
    public TypeShouldBuilder NotBePartial() =>
        AddAssertion("NotBePartial", "Type {Name} was partial", x => !x.IsPartial);

    public RuleResult GetResult() =>
        ArchitectureQueryExecutor.Execute(
            new EntityQuery<TypeDefinition>(
                inputPath,
                ArchitectureModelLoader.GetSource(inputPath),
                conditionGroups,
                assertions
            ),
            EntityDescriptors.Types,
            ArchitectureModelLoader.Load
        );

    private TypeShouldBuilder AddAssertion(
        string ruleId,
        string message,
        System.Func<TypeDefinition, bool> predicate
    )
    {
        var next = assertions
            .Append(new RuleDefinition<TypeDefinition>(ruleId, message, predicate))
            .ToList();
        return new TypeShouldBuilder(inputPath, conditionGroups, next);
    }
}
