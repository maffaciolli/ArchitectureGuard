using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent.Execution;
using ArchitectureGuard.Roslyn.Loading;
using ArchitectureGuard.Roslyn.Model;

namespace ArchitectureGuard.Fluent;

public sealed class TypeShouldBuilder
{
    private readonly string inputPath;
    private readonly IReadOnlyList<(
        PredicateGroup Group,
        RuleDefinition<TypeDefinition> Rule
    )> conditions;
    private readonly IReadOnlyList<RuleDefinition<TypeDefinition>> assertions;

    internal TypeShouldBuilder(
        string inputPath,
        IReadOnlyList<(PredicateGroup Group, RuleDefinition<TypeDefinition> Rule)> conditions,
        IReadOnlyList<RuleDefinition<TypeDefinition>>? assertions = null
    )
    {
        this.inputPath = inputPath;
        this.conditions = conditions;
        this.assertions = assertions ?? [];
    }

    public TypeShouldBuilder HaveNameStartingWith(string prefix) =>
        AddAssertion(
            "HaveNameStartingWith",
            $"Type {{Name}} did not start with {prefix}",
            x => x.Name.StartsWith(prefix)
        );

    public TypeShouldBuilder HaveNameEndingWith(string suffix) =>
        AddAssertion(
            "HaveNameEndingWith",
            $"Type {{Name}} did not end with {suffix}",
            x => x.Name.EndsWith(suffix)
        );

    public TypeShouldBuilder HaveName(string name) =>
        AddAssertion("HaveName", $"Type {{Name}} did not equal {name}", x => x.Name == name);

    public TypeShouldBuilder ResideInNamespace(string value) =>
        AddAssertion(
            "ResideInNamespace",
            $"Type {{Name}} did not reside in namespace {value}",
            x => x.Namespace == value
        );

    public RuleResult GetResult()
    {
        var source = string.Equals(
            Path.GetExtension(inputPath),
            ".csproj",
            System.StringComparison.OrdinalIgnoreCase
        )
            ? EntitySource.Project
            : EntitySource.Solution;
        var query = new EntityQuery<TypeDefinition>(inputPath, source, conditions, assertions);
        var context = new ArchitectureContext(
            inputPath,
            path =>
            {
                var loader = new SolutionLoader();
                var builder = new ArchitectureModelBuilder();
                var extension = Path.GetExtension(path);
                var solution = string.Equals(
                    extension,
                    ".csproj",
                    System.StringComparison.OrdinalIgnoreCase
                )
                    ? loader.OpenProjectAsync(path).GetAwaiter().GetResult().Solution
                    : loader.OpenSolutionAsync(path).GetAwaiter().GetResult();
                return builder.BuildAsync(solution).GetAwaiter().GetResult();
            }
        );

        return new ArchitectureQueryExecutor().Execute(query, context);
    }

    private TypeShouldBuilder AddAssertion(
        string ruleId,
        string message,
        System.Func<TypeDefinition, bool> predicate
    )
    {
        var next = assertions
            .Append(new RuleDefinition<TypeDefinition>(ruleId, message, predicate))
            .ToList();
        return new TypeShouldBuilder(inputPath, conditions, next);
    }
}
