using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace ArchitectureGuard.Roslyn.Model;

/// <summary>The names the model uses for types it refers to.</summary>
internal static class TypeNames
{
    /// <summary>
    /// Namespace and containing types, then the name, without type arguments: A.B.Outer.Inner.
    /// A name that doesn't bind keeps the qualifier it is written with, because Roslyn nests its
    /// error type in an error type for each unbound qualifier.
    /// </summary>
    public static string FullName(INamedTypeSymbol type)
    {
        var name = type.Name;
        for (
            var container = type.ContainingSymbol;
            container
                is INamespaceOrTypeSymbol
                    and not INamespaceSymbol { IsGlobalNamespace: true };
            container = container.ContainingSymbol
        )
        {
            name = container.Name + "." + name;
        }

        return name;
    }

    /// <summary>
    /// The base class chain, nearest first, up to <c>System.Object</c>. A base that doesn't bind
    /// ends the chain: Roslyn takes an unbound first base of a class for its base class.
    /// </summary>
    public static IReadOnlyList<string> BaseTypes(INamedTypeSymbol type)
    {
        var names = new List<string>();
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            names.Add(FullName(current.OriginalDefinition));
        }

        return names;
    }

    /// <summary>
    /// Every interface the type implements, also through its base types and other interfaces,
    /// sorted.
    /// </summary>
    public static IReadOnlyList<string> Interfaces(INamedTypeSymbol type) =>
        type
            .AllInterfaces.Select(@interface => FullName(@interface.OriginalDefinition))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToArray();
}
