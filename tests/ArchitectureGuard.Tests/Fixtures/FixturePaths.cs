using System;
using System.IO;

namespace ArchitectureGuard.Tests.Fixtures;

internal static class FixturePaths
{
    public static string FixtureSolution => FixtureFile("ArchitectureGuard.Fixtures.slnx");

    /// <summary>The same fixture project, placed inside a solution folder.</summary>
    public static string FixtureSolutionWithFolders =>
        FixtureFile("ArchitectureGuard.Fixtures.Folders.slnx");

    private static string FixtureFile(string fileName) =>
        Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "fixtures", fileName)
        );
}
