using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArchitectureGuard.Core.Model;
using Microsoft.CodeAnalysis;

namespace ArchitectureGuard.Roslyn.Model;

public sealed class ArchitectureModelBuilder
{
    public async Task<ArchitectureModel> BuildAsync(
        Solution solution,
        CancellationToken cancellationToken = default
    )
    {
        var declarations = await new DeclarationIndexBuilder()
            .BuildAsync(solution, cancellationToken)
            .ConfigureAwait(false);

        var types = declarations
            .GroupBy(x => x.SymbolId)
            .Select(group =>
            {
                var first = group.First();
                return new TypeDefinition(
                    first.SymbolId,
                    first.Name,
                    first.Namespace,
                    first.Kind,
                    group.Any(x => x.IsPublic),
                    group.Any(x => x.IsInternal),
                    group.Any(x => x.IsPartial),
                    first.IsSealed,
                    first.IsAbstract,
                    first.IsStatic,
                    group.Any(x => x.IsFileScopedNamespace),
                    first.ProjectName,
                    first.DocumentPath,
                    group
                        .SelectMany(x => x.Dependencies)
                        .Distinct()
                        .Order(StringComparer.Ordinal)
                        .ToArray(),
                    first.BaseTypes,
                    first.Interfaces
                );
            })
            .OrderBy(x => x.Namespace)
            .ThenBy(x => x.Name)
            .ToArray();

        var namespaces = declarations
            .GroupBy(x => x.Namespace)
            .Select(group =>
            {
                var ordered = group.ToArray();
                var forms = ordered
                    .Select(x =>
                        x.IsFileScopedNamespace
                            ? NamespaceForm.FileScoped
                            : NamespaceForm.BlockScoped
                    )
                    .Distinct()
                    .ToArray();
                var form =
                    group.Key.Length == 0 ? NamespaceForm.Unknown
                    : forms.Length == 1 ? forms[0]
                    : NamespaceForm.Mixed;

                return new NamespaceDefinition(
                    group.Key,
                    form,
                    ordered.Select(x => x.SymbolId).Distinct().OrderBy(x => x).ToArray(),
                    ordered.Select(x => x.ProjectName).Distinct().OrderBy(x => x).ToArray(),
                    ordered.Select(x => x.DocumentPath).Distinct().OrderBy(x => x).ToArray()
                );
            })
            .OrderBy(x => x.FullName)
            .ThenBy(x => x.Form)
            .ToArray();

        return new ArchitectureModel(types, namespaces);
    }
}
