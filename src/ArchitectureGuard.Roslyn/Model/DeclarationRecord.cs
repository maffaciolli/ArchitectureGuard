using System.Collections.Generic;
using ArchitectureGuard.Core.Model;

namespace ArchitectureGuard.Roslyn.Model;

internal sealed record DeclarationRecord(
    string SymbolId,
    string Name,
    string Namespace,
    bool IsPartial,
    bool IsSealed,
    bool IsAbstract,
    bool IsStatic,
    bool IsFileScopedNamespace,
    bool IsPublic,
    bool IsInternal,
    string ProjectName,
    string? DocumentPath,
    TypeKind Kind,
    IReadOnlyCollection<string> Dependencies,
    IReadOnlyList<string> BaseTypes,
    IReadOnlyList<string> Interfaces
);
