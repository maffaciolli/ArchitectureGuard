namespace ArchitectureGuard.Core.Model;

public sealed record ArchitectureModel(
    IReadOnlyList<TypeDefinition> Types,
    IReadOnlyList<NamespaceDefinition> Namespaces
);
