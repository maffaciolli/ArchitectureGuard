using System;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// The inheritance rules, shared by <see cref="TypeConditionBuilder"/> and
/// <see cref="TypeShouldBuilder"/> so that each has the same name, predicate and message on both
/// sides. Both take a type's full name without type arguments and match it exactly.
/// </summary>
internal static class TypeHierarchyRules
{
    public static RuleDefinition<TypeDefinition> Inherit(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new RuleDefinition<TypeDefinition>(
            "Inherit",
            $"Type {{Name}} did not inherit {name}",
            type => type.BaseTypes.Contains(name, StringComparer.Ordinal)
        );
    }

    public static RuleDefinition<TypeDefinition> ImplementInterface(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new RuleDefinition<TypeDefinition>(
            "ImplementInterface",
            $"Type {{Name}} did not implement {name}",
            type => type.Interfaces.Contains(name, StringComparer.Ordinal)
        );
    }
}
