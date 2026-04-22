using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchitectureGuard.Roslyn.Model;

internal sealed class DeclarationIndexBuilder
{
    public async Task<IReadOnlyList<DeclarationRecord>> BuildAsync(
        Solution solution,
        CancellationToken cancellationToken = default
    )
    {
        var declarations = new List<DeclarationRecord>();

        foreach (var project in solution.Projects)
        {
            var compilation = await project
                .GetCompilationAsync(cancellationToken)
                .ConfigureAwait(false);
            if (compilation is null)
            {
                continue;
            }

            foreach (var syntaxTree in compilation.SyntaxTrees)
            {
                var syntaxRoot = await syntaxTree
                    .GetRootAsync(cancellationToken)
                    .ConfigureAwait(false);
                var semanticModel = compilation.GetSemanticModel(syntaxTree);

                foreach (
                    var typeDeclaration in syntaxRoot
                        .DescendantNodesAndSelf()
                        .OfType<TypeDeclarationSyntax>()
                )
                {
                    var symbol = semanticModel.GetDeclaredSymbol(
                        typeDeclaration,
                        cancellationToken
                    );
                    if (symbol is null)
                    {
                        continue;
                    }

                    declarations.Add(
                        CreateDeclaration(
                            project.Name,
                            syntaxTree.FilePath,
                            typeDeclaration,
                            symbol
                        )
                    );
                }
            }
        }

        return declarations;
    }

    private static DeclarationRecord CreateDeclaration(
        string projectName,
        string? documentPath,
        TypeDeclarationSyntax typeDeclaration,
        INamedTypeSymbol symbol
    )
    {
        var kind = typeDeclaration switch
        {
            ClassDeclarationSyntax => "Class",
            InterfaceDeclarationSyntax => "Interface",
            RecordDeclarationSyntax recordDeclaration
                when recordDeclaration.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) =>
                "RecordStruct",
            RecordDeclarationSyntax => "Record",
            _ => "Class",
        };

        var isPublic = symbol.DeclaredAccessibility == Accessibility.Public;
        var isInternal = symbol.DeclaredAccessibility == Accessibility.Internal;
        var isPartial = typeDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword);
        var isFileScopedNamespace = typeDeclaration
            .Ancestors()
            .OfType<FileScopedNamespaceDeclarationSyntax>()
            .Any();
        var @namespace = symbol.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : symbol.ContainingNamespace.ToDisplayString();

        return new DeclarationRecord(
            symbol.ToDisplayString(),
            symbol.Name,
            @namespace,
            isPartial,
            isFileScopedNamespace,
            isPublic,
            isInternal,
            projectName,
            documentPath,
            kind
        );
    }
}
