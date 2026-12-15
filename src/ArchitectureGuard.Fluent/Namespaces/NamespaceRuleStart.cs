using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Fluent.Execution;

namespace ArchitectureGuard.Fluent;

public sealed class NamespaceRuleStart
{
    private readonly string inputPath;

    internal NamespaceRuleStart(string inputPath)
    {
        this.inputPath = inputPath;
    }

    public NamespaceConditionBuilder That() =>
        new(inputPath, ConditionGroups.None<NamespaceDefinition>());
}
