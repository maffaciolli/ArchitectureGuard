using System;
using System.IO;

namespace ArchitectureGuard.Tests.Fixtures;

internal static class FixturePaths
{
    public static string FixtureSolution =>
        Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "fixtures",
                "ArchitectureGuard.Fixtures.slnx"
            )
        );
}
