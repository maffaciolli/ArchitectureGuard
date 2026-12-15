using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CoreTypeKind = ArchitectureGuard.Core.Model.TypeKind;

namespace ArchitectureGuard.Roslyn.Model;

internal sealed class DeclarationIndexBuilder
{
    public async Task<IReadOnlyList<DeclarationRecord>> BuildAsync(
        Solution solution,
        CancellationToken cancellationToken = default
    )
    {
        var declarations = new List<DeclarationRecord>();

        // The model holds only code people wrote. Source generators run inside GetCompilationAsync,
        // so every project, including the ones others reference, loses its analyzer references:
        // no generator runs (which also saves its cost), and every syntax tree in a compilation is
        // one of the project's documents. Generated parts of a partial type are therefore ignored,
        // and so is any accessibility that only a generated part declares.
        var withoutGenerators = solution.ProjectIds.Aggregate(solution, (current, projectId) =>
            current.WithProjectAnalyzerReferences(projectId, [])
        );

        foreach (var project in withoutGenerators.Projects)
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

                // A C# 14 extension block declares members of its enclosing static class, not a
                // type of its own, so it is skipped. The static class is indexed as usual.
                foreach (
                    var typeDeclaration in syntaxRoot
                        .DescendantNodesAndSelf()
                        .OfType<TypeDeclarationSyntax>()
                        .Where(declaration => declaration is not ExtensionBlockDeclarationSyntax)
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
        // These are all the TypeDeclarationSyntax kinds in Roslyn 5.13 apart from extension blocks,
        // which BuildAsync skips. A Roslyn upgrade can add more, and those must get their own case,
        // not pass as a class.
        var kind = typeDeclaration switch
        {
            ClassDeclarationSyntax => CoreTypeKind.Class,
            StructDeclarationSyntax => CoreTypeKind.Struct,
            InterfaceDeclarationSyntax => CoreTypeKind.Interface,
            RecordDeclarationSyntax recordDeclaration
                when recordDeclaration.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) =>
                CoreTypeKind.RecordStruct,
            RecordDeclarationSyntax => CoreTypeKind.Record,
            _ => throw new NotSupportedException(
                $"Type declaration kind {typeDeclaration.Kind()} is not supported."
            ),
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
