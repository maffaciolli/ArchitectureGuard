namespace ArchitectureGuard.Core.Model;

public sealed record NamespaceDefinition(
    string FullName,
    NamespaceForm Form,
    IReadOnlyList<string> TypeIds,
    IReadOnlyList<string> ProjectNames,
    IReadOnlyList<string?> DocumentPaths
);
