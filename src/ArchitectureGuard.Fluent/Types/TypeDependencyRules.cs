using System;
using System.Collections.Generic;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;

namespace ArchitectureGuard.Fluent;

/// <summary>
/// The dependency rules, shared by <see cref="TypeConditionBuilder"/> and
/// <see cref="TypeShouldBuilder"/> so that each has the same name, predicate and message on both
/// sides.
/// </summary>
internal static class TypeDependencyRules
{
    public static RuleDefinition<TypeDefinition> HaveDependencyOn(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new RuleDefinition<TypeDefinition>(
            "HaveDependencyOn",
            $"Type {{Name}} did not depend on {name}",
            type => DependenciesOn(type, name).Any()
        );
    }

    public static RuleDefinition<TypeDefinition> NotHaveDependencyOn(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new RuleDefinition<TypeDefinition>(
            "NotHaveDependencyOn",
            $"Type {{Name}} depended on {name}",
            type => !DependenciesOn(type, name).Any(),
            type => string.Join(", ", DependenciesOn(type, name))
        );
    }

    // name matches itself and anything inside it, whole names only: A.B matches A.B and A.B.C
    // but not A.BC. So it can be a namespace, which covers its child namespaces, or a type, which
    // covers its nested types.
    private static IEnumerable<string> DependenciesOn(TypeDefinition type, string name) =>
        type.Dependencies.Where(dependency =>
            dependency.StartsWith(name, StringComparison.Ordinal)
            && (dependency.Length == name.Length || dependency[name.Length] == '.')
        );
}
