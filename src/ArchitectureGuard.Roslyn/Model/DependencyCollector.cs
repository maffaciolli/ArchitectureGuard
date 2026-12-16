using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace ArchitectureGuard.Roslyn.Model;

/// <summary>
/// Collects the full names of the types one type declaration uses, for
/// <see cref="Core.Model.TypeDefinition.Dependencies"/>.
/// </summary>
/// <remarks>
/// The declaration is read whole, apart from types nested in it, which are indexed as types of
/// their own. A C# 14 extension block is not one: its members belong to the static class around
/// it, so it is read too. Doc comments and <c>using</c> directives aren't part of the declaration.
/// <para>
/// Member bodies, expression bodies, constructor initializers and initializers are read from their
/// <see cref="IOperation"/> trees. Roslyn binds each one in one go, and reading it costs next to
/// nothing, while asking the semantic model about every syntax node in it took about twice as long.
/// An operation contributes the type of its value, the type that declares the member it uses (so
/// an extension method call depends on its static class), the type it names (as in typeof, a
/// pattern or a local declaration) and the type arguments of all of these. Everything else, such
/// as base types, attributes and member signatures, is read from the syntax.
/// </para>
/// <para>
/// Source generators don't run (see <see cref="DeclarationIndexBuilder"/>), so the names they
/// would declare don't bind. Such a name is recorded as it is written, which a rule can still
/// match when it is qualified: <c>Gen.Thing</c> as a type, and <c>Gen.Thing</c> in front of a
/// member access such as <c>Gen.Thing.Create()</c>. An unqualified name that doesn't bind in an
/// expression, such as <c>Thing.Create()</c>, is left out, because it may as well be a member a
/// generator adds to this type.
/// </para>
/// </remarks>
internal sealed class DependencyCollector
{
    private readonly SemanticModel semanticModel;
    private readonly INamedTypeSymbol self;
    private readonly CancellationToken cancellationToken;
    private readonly HashSet<string> dependencies = new(StringComparer.Ordinal);

    private DependencyCollector(
        SemanticModel semanticModel,
        INamedTypeSymbol self,
        CancellationToken cancellationToken
    )
    {
        this.semanticModel = semanticModel;
        this.self = self;
        this.cancellationToken = cancellationToken;
    }

    public static IReadOnlyCollection<string> Collect(
        TypeDeclarationSyntax declaration,
        INamedTypeSymbol symbol,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        var collector = new DependencyCollector(semanticModel, symbol, cancellationToken);
        collector.Walk(declaration);
        return collector.dependencies;
    }

    private void Walk(SyntaxNode node)
    {
        // Without an operation, as for a method with no body, the syntax is read instead.
        var body = HasOperation(node) ? semanticModel.GetOperation(node, cancellationToken) : null;
        if (body is not null)
        {
            AddOperation(body);
        }

        foreach (var child in node.ChildNodes())
        {
            if (
                child is TypeDeclarationSyntax and not ExtensionBlockDeclarationSyntax
                || body is not null && IsReadWithOperation(child, node)
            )
            {
                continue;
            }

            Visit(child);
            Walk(child);
        }
    }

    // The nodes whose operation holds a body or an initializer: a method, constructor, operator or
    // accessor (its body, expression body and constructor initializer), the expression body of a
    // property or indexer, and the initializer of a field, property, parameter or enum member.
    private static bool HasOperation(SyntaxNode node) =>
        node
            is BaseMethodDeclarationSyntax
                or AccessorDeclarationSyntax
                or ArrowExpressionClauseSyntax
                {
                    Parent: PropertyDeclarationSyntax or IndexerDeclarationSyntax
                }
                or EqualsValueClauseSyntax;

    // Whether the operation of node, from HasOperation, already covers its child.
    private static bool IsReadWithOperation(SyntaxNode child, SyntaxNode node) =>
        node is ArrowExpressionClauseSyntax or EqualsValueClauseSyntax
        || child is BlockSyntax or ArrowExpressionClauseSyntax or ConstructorInitializerSyntax;

    private void Visit(SyntaxNode node)
    {
        var symbolInfo = semanticModel.GetSymbolInfo(node, cancellationToken);
        if (symbolInfo.Symbol is { } symbol)
        {
            AddSymbol(symbol);
        }
        else
        {
            foreach (var candidate in symbolInfo.CandidateSymbols)
            {
                AddSymbol(candidate);
            }
        }

        if (node is not ExpressionSyntax expression)
        {
            return;
        }

        var typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);
        foreach (var type in new[] { typeInfo.Type, typeInfo.ConvertedType })
        {
            if (type is not IErrorTypeSymbol || NamesUnboundTypeInFull(expression))
            {
                AddType(type);
            }
        }

        if (expression is MemberAccessExpressionSyntax memberAccess)
        {
            AddUnboundQualifier(memberAccess);
        }
    }

    private void AddOperation(IOperation root)
    {
        foreach (var operation in root.DescendantsAndSelf())
        {
            if (operation.Type is not IErrorTypeSymbol || NamesUnboundTypeInFull(operation.Syntax))
            {
                AddType(operation.Type);
            }

            switch (operation)
            {
                case IInvocationOperation invocation:
                    AddMethod(invocation.TargetMethod);
                    break;
                case IMemberReferenceOperation reference:
                    AddSymbol(reference.Member);
                    break;
                case IObjectCreationOperation creation:
                    AddMethod(creation.Constructor);
                    break;
                case IConversionOperation conversion:
                    AddMethod(conversion.OperatorMethod);
                    break;
                case IBinaryOperation binary:
                    AddMethod(binary.OperatorMethod);
                    break;
                case IUnaryOperation unary:
                    AddMethod(unary.OperatorMethod);
                    break;
                case IIncrementOrDecrementOperation incrementOrDecrement:
                    AddMethod(incrementOrDecrement.OperatorMethod);
                    break;
                case ICompoundAssignmentOperation compoundAssignment:
                    AddMethod(compoundAssignment.OperatorMethod);
                    break;
                case ITypeOfOperation typeOf:
                    AddType(typeOf.TypeOperand);
                    break;
                case ISizeOfOperation sizeOf:
                    AddType(sizeOf.TypeOperand);
                    break;
                case IIsTypeOperation isType:
                    AddType(isType.TypeOperand);
                    break;
                case IPatternOperation pattern:
                    AddType(pattern.NarrowedType);
                    break;
                case IVariableDeclaratorOperation declarator:
                    AddType(declarator.Symbol.Type);
                    break;
                case ICatchClauseOperation catchClause:
                    AddType(catchClause.ExceptionType);
                    break;
                case ILocalFunctionOperation localFunction:
                    AddSignature(localFunction.Symbol);
                    break;
                case IAnonymousFunctionOperation anonymousFunction:
                    AddSignature(anonymousFunction.Symbol);
                    break;
                case IInvalidOperation invalid when invalid.Parent is not IInvalidOperation:
                    // Code that doesn't bind, such as a call on a type a generator would declare.
                    foreach (var node in invalid.Syntax.DescendantNodesAndSelf())
                    {
                        if (node is MemberAccessExpressionSyntax memberAccess)
                        {
                            AddUnboundQualifier(memberAccess);
                        }
                    }

                    break;
            }
        }
    }

    private void AddSymbol(ISymbol symbol)
    {
        switch (symbol)
        {
            case ITypeSymbol type:
                AddType(type);
                break;
            case IMethodSymbol method:
                AddMethod(method);
                break;
            case IPropertySymbol or IFieldSymbol or IEventSymbol:
                AddType(symbol.ContainingType);
                break;
        }
    }

    private void AddMethod(IMethodSymbol? method)
    {
        if (method is null)
        {
            return;
        }

        AddType(method.ContainingType);
        foreach (var typeArgument in method.TypeArguments)
        {
            AddType(typeArgument);
        }
    }

    private void AddSignature(IMethodSymbol method)
    {
        AddType(method.ReturnType);
        foreach (var parameter in method.Parameters)
        {
            AddType(parameter.Type);
        }
    }

    private void AddType(ITypeSymbol? type)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                AddType(array.ElementType);
                break;
            case IPointerTypeSymbol pointer:
                AddType(pointer.PointedAtType);
                break;
            case IFunctionPointerTypeSymbol functionPointer:
                AddSignature(functionPointer.Signature);
                break;
            case INamedTypeSymbol named:
                // A member of a C# 14 extension block is declared by the extension, an unnamed
                // type inside the static class: depend on the static class.
                var definition = named.OriginalDefinition.IsExtension
                    ? named.OriginalDefinition.ContainingType
                    : named.OriginalDefinition;
                if (
                    definition is not null
                    && definition.Name.Length > 0
                    && !definition.IsAnonymousType
                    && !IsSelfOrNestedInSelf(definition)
                )
                {
                    dependencies.Add(FullName(definition));
                }

                foreach (var typeArgument in named.TypeArguments)
                {
                    AddType(typeArgument);
                }

                break;
        }
    }

    // Records Gen.Thing in Gen.Thing.Create() when Gen.Thing doesn't bind. Roslyn gives such a
    // name no type in an expression, unlike in a type position, so it is read from the syntax.
    // Only the longest qualifier counts: in Gen.Thing.Create().Run() that is Gen.Thing, not Gen.
    private void AddUnboundQualifier(MemberAccessExpressionSyntax memberAccess)
    {
        if (
            memberAccess.Parent is MemberAccessExpressionSyntax outer
            && outer.Expression == memberAccess
        )
        {
            return;
        }

        var segments = new List<(ExpressionSyntax Node, string Name)>();
        if (!TryGetDottedName(memberAccess.Expression, segments) || IsBound(segments[^1].Node))
        {
            return;
        }

        // The longest prefix that binds decides. A namespace stands for the part of the name
        // that is written before the unbound part, as in Infra.Missing.Create(). Anything else
        // that binds, such as a field in field.Missing or a type in Context.Default.Value, means
        // the unbound part is a member, and the bound part has already been recorded.
        for (var index = segments.Count - 2; index >= 0; index--)
        {
            var bound = semanticModel.GetSymbolInfo(segments[index].Node, cancellationToken).Symbol;
            if (bound is null)
            {
                continue;
            }

            if (bound is INamespaceSymbol { IsGlobalNamespace: false } @namespace)
            {
                dependencies.Add(
                    @namespace.ToDisplayString() + "." + JoinNames(segments, index + 1)
                );
            }

            return;
        }

        if (segments.Count > 1)
        {
            dependencies.Add(JoinNames(segments, 0));
        }
    }

    // Reads A.B.C (also global::A.B.C and A.B<T>.C) into its names, each with the node that
    // ends with it. Fails for anything that is not a plain dotted name, such as a call or this.
    private static bool TryGetDottedName(
        ExpressionSyntax expression,
        List<(ExpressionSyntax Node, string Name)> segments
    )
    {
        switch (expression)
        {
            case SimpleNameSyntax name:
                segments.Add((name, name.Identifier.ValueText));
                return true;
            case AliasQualifiedNameSyntax aliasQualified
                when aliasQualified.Alias.Identifier.IsKind(SyntaxKind.GlobalKeyword):
                segments.Add((aliasQualified, aliasQualified.Name.Identifier.ValueText));
                return true;
            case MemberAccessExpressionSyntax memberAccess
                when memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression)
                    && TryGetDottedName(memberAccess.Expression, segments):
                segments.Add((memberAccess, memberAccess.Name.Identifier.ValueText));
                return true;
            default:
                return false;
        }
    }

    private bool IsBound(ExpressionSyntax expression)
    {
        var symbolInfo = semanticModel.GetSymbolInfo(expression, cancellationToken);
        return symbolInfo.Symbol is not null || !symbolInfo.CandidateSymbols.IsEmpty;
    }

    private static string JoinNames(List<(ExpressionSyntax Node, string Name)> segments, int start)
    {
        var names = new string[segments.Count - start];
        for (var index = start; index < segments.Count; index++)
        {
            names[index - start] = segments[index].Name;
        }

        return string.Join(".", names);
    }

    // Whether the error type Roslyn gives an unbound name at this node holds the whole name. It
    // doesn't for a qualifier: Gen and Gen.Qualified in the type Gen.Qualified.Thing, where the
    // whole name and its last part, Thing, both have the right error type. Nor does it for
    // App.Generated in an expression when App is a namespace: that error type drops the
    // namespace, so AddUnboundQualifier reads the name from the syntax instead.
    private bool NamesUnboundTypeInFull(SyntaxNode node)
    {
        var name = node;
        while (
            name.Parent is QualifiedNameSyntax { Right: var right } && right == name
            || name.Parent is AliasQualifiedNameSyntax { Name: var aliased } && aliased == name
        )
        {
            name = name.Parent;
        }

        if (name.Parent is QualifiedNameSyntax qualified && qualified.Left == name)
        {
            return false;
        }

        var memberAccess = node switch
        {
            MemberAccessExpressionSyntax access => access,
            _ when node.Parent is MemberAccessExpressionSyntax parent && parent.Name == node =>
                parent,
            _ => null,
        };
        return memberAccess is null
            || semanticModel.GetSymbolInfo(memberAccess.Expression, cancellationToken).Symbol
                is not INamespaceSymbol;
    }

    private bool IsSelfOrNestedInSelf(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, self))
            {
                return true;
            }
        }

        return false;
    }

    // Namespace and containing types, then the name, without type arguments: A.B.Outer.Inner.
    // A name that doesn't bind keeps the qualifier it is written with, because Roslyn nests its
    // error type in an error type for each unbound qualifier.
    private static string FullName(INamedTypeSymbol type)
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
}
