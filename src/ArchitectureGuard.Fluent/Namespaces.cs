namespace ArchitectureGuard.Fluent;

public static class Namespaces
{
    public static NamespaceRuleStart FromSolution(string solutionPath) => new(solutionPath);

    public static NamespaceRuleStart FromProject(string projectPath) => new(projectPath);
}
