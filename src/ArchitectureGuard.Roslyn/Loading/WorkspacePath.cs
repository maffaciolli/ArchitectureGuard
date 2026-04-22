using System;
using System.IO;

namespace ArchitectureGuard.Roslyn.Loading;

internal sealed record WorkspacePath(string FullPath, bool IsSolution)
{
    public static WorkspacePath Parse(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Workspace path is required.", nameof(path));
        }

        var fullPath = Path.GetFullPath(path);
        var extension = Path.GetExtension(fullPath);

        return extension.ToLowerInvariant() switch
        {
            ".sln" => new WorkspacePath(fullPath, true),
            ".slnx" => new WorkspacePath(fullPath, true),
            ".csproj" => new WorkspacePath(fullPath, false),
            _ => throw new ArgumentException(
                "Only .sln, .slnx, and .csproj inputs are supported.",
                nameof(path)
            ),
        };
    }
}
