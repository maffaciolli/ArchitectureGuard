namespace ArchitectureGuard.Core.Model;

public sealed record TypeDefinition(
    string Id,
    string Name,
    string Namespace,
    TypeKind Kind,
    bool IsPublic,
    bool IsInternal,
    bool IsPartial,
    bool IsInFileScopedNamespace,
    string ProjectName,
    string? DocumentPath
);
