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
        // These are all the TypeDeclarationSyntax kinds in Roslyn 4.14. A Roslyn upgrade can add
        // more (C# 14 extension blocks), and those must get their own case, not pass as a class.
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
