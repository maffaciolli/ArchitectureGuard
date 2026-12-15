using System;
using System.IO;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Roslyn.Loading;
using ArchitectureGuard.Roslyn.Model;

namespace ArchitectureGuard.Fluent.Execution;

/// <summary>Builds the architecture model for a rule's input path.</summary>
/// <remarks>
/// Every call opens a fresh MSBuildWorkspace and caches nothing. Rules don't call it directly:
/// they go through <see cref="ArchitectureModelCache.Shared"/>, which calls it once per input path.
/// </remarks>
internal static class ArchitectureModelLoader
{
    public static EntitySource GetSource(string inputPath) =>
        string.Equals(Path.GetExtension(inputPath), ".csproj", StringComparison.OrdinalIgnoreCase)
            ? EntitySource.Project
            : EntitySource.Solution;

    public static ArchitectureModel Load(string inputPath)
    {
        var loader = new SolutionLoader();
        var solution =
            GetSource(inputPath) == EntitySource.Project
                ? loader.OpenProjectAsync(inputPath).GetAwaiter().GetResult().Solution
                : loader.OpenSolutionAsync(inputPath).GetAwaiter().GetResult();

        return new ArchitectureModelBuilder().BuildAsync(solution).GetAwaiter().GetResult();
    }
}
