namespace ArchitectureGuard.Core.Model;

/// <summary>A type declared in source, with its partial declarations merged.</summary>
/// <param name="Id">The type's display string, such as <c>App.Orders.Order&lt;T&gt;</c>.</param>
/// <param name="Name">The type's name, without namespace or type parameters.</param>
/// <param name="Namespace">The containing namespace, or an empty string for the global namespace.</param>
/// <param name="Kind">The kind of declaration.</param>
/// <param name="IsPublic">Whether the type is declared public.</param>
/// <param name="IsInternal">Whether the type is declared internal.</param>
/// <param name="IsPartial">Whether any declaration of the type is partial.</param>
/// <param name="IsSealed">
/// Whether the type is a class or record declared <c>sealed</c>, on any of its declarations, even
/// one in a generated file on disk. False for a static class, a struct or a record struct, though
/// Roslyn reports structs as sealed.
/// </param>
/// <param name="IsAbstract">
/// Whether the type is a class or record declared <c>abstract</c>, counted like
/// <paramref name="IsSealed"/>. False for an interface or a static class, though Roslyn reports
/// interfaces as abstract.
/// </param>
/// <param name="IsStatic">
/// Whether the type is a static class, counted like <paramref name="IsSealed"/>.
/// </param>
/// <param name="IsInFileScopedNamespace">Whether any declaration sits in a file-scoped namespace.</param>
/// <param name="ProjectName">The project that declares the type.</param>
/// <param name="DocumentPath">The file of the first declaration.</param>
/// <param name="Dependencies">
/// The full names of the types this type's source uses, without type arguments, sorted and
/// distinct: <c>App.Orders.Order</c>, <c>App.Orders.Order.Line</c> for a nested type. They come
/// from base types, attributes, member signatures and member bodies of every declaration, but not
/// from types nested in it, which are types of their own. The type itself and its nested types
/// are left out. A name that doesn't bind, for example because a source generator would declare
/// it, is recorded as it is written.
/// </param>
/// <param name="BaseTypes">
/// The full names of the base class chain, nearest first, up to <c>System.Object</c>, named like
/// <paramref name="Dependencies"/>. Empty for an interface. A base that doesn't bind ends the chain.
/// </param>
/// <param name="Interfaces">
/// The full names of every interface the type implements, also through its base types and other
/// interfaces, named like <paramref name="Dependencies"/> and sorted.
/// </param>
public sealed record TypeDefinition(
    string Id,
    string Name,
    string Namespace,
    TypeKind Kind,
    bool IsPublic,
    bool IsInternal,
    bool IsPartial,
    bool IsSealed,
    bool IsAbstract,
    bool IsStatic,
    bool IsInFileScopedNamespace,
    string ProjectName,
    string? DocumentPath,
    IReadOnlyList<string> Dependencies,
    IReadOnlyList<string> BaseTypes,
    IReadOnlyList<string> Interfaces
);
