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

    public TypeConditionBuilder That() => new(inputPath, ConditionGroups.None<TypeDefinition>());
}
