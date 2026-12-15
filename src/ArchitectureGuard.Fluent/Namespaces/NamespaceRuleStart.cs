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

    /// <summary>Starts the conditions that select the namespaces to check. A condition must follow.</summary>
    public NamespaceConditionBuilder That() =>
        new(inputPath, RuleGroups.None<NamespaceDefinition>());

    /// <summary>Checks every namespace, with no conditions. An assertion must follow.</summary>
    public NamespaceShouldBuilder Should() =>
        new(
            inputPath,
            RuleGroups.None<NamespaceDefinition>(),
            RuleGroups.None<NamespaceDefinition>()
        );
}
