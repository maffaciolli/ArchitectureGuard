namespace ArchitectureGuard.Fluent;

public static class Types
{
    public static TypeRuleStart FromSolution(string solutionPath) => new(solutionPath);

    public static TypeRuleStart FromProject(string projectPath) => new(projectPath);
}
