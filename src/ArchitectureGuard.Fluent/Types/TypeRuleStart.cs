using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

public sealed class TypeRuleStart
{
    private readonly string inputPath;

    internal TypeRuleStart(string inputPath)
    {
        this.inputPath = inputPath;
    }

    /// <summary>Starts the conditions that select the types to check. A condition must follow.</summary>
    public TypeConditionBuilder That() => new(inputPath, RuleGroups.None<TypeDefinition>());

    /// <summary>Checks every type, with no conditions. An assertion must follow.</summary>
    public TypeShouldBuilder Should() =>
        new(inputPath, RuleGroups.None<TypeDefinition>(), RuleGroups.None<TypeDefinition>());
}
