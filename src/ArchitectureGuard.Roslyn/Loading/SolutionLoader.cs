using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

namespace ArchitectureGuard.Roslyn.Loading;

/// <summary>Loads Roslyn solutions from disk.</summary>
public sealed class SolutionLoader
{
    /// <summary>Opens a solution using MSBuildWorkspace.</summary>
    public async Task<Solution> OpenSolutionAsync(
        string solutionPath,
        CancellationToken cancellationToken = default
    )
    {
        var path = WorkspacePath.Parse(solutionPath);
        if (!path.IsSolution)
        {
            throw new ArgumentException("Expected a .sln or .slnx path.", nameof(solutionPath));
        }

        if (!File.Exists(path.FullPath))
        {
            throw new FileNotFoundException("Solution file was not found.", path.FullPath);
        }

        RoslynWarmUp.Start();
        try
        {
            // Roslyn 5 reads both .sln and .slnx, including projects nested in solution folders.
            using var workspace = MSBuildWorkspace.Create();
            var solution = await workspace.OpenSolutionAsync(
                path.FullPath,
                cancellationToken: cancellationToken
            );
            ThrowIfWorkspaceFailed(path.FullPath, "solution", workspace);

            return solution;
        }
        catch (Exception ex) when (ex is not ArgumentException and not FileNotFoundException)
        {
            throw new SolutionLoadException($"Failed to load solution '{path.FullPath}'.", ex);
        }
    }

    /// <summary>Opens a project using MSBuildWorkspace.</summary>
    public async Task<Project> OpenProjectAsync(
        string projectPath,
        CancellationToken cancellationToken = default
    )
    {
        var path = WorkspacePath.Parse(projectPath);
        if (path.IsSolution)
        {
            throw new ArgumentException("Expected a .csproj path.", nameof(projectPath));
        }

        if (!File.Exists(path.FullPath))
        {
            throw new FileNotFoundException("Project file was not found.", path.FullPath);
        }

        RoslynWarmUp.Start();
        try
        {
            using var workspace = MSBuildWorkspace.Create();
            var project = await workspace.OpenProjectAsync(
                path.FullPath,
                cancellationToken: cancellationToken
            );
            ThrowIfWorkspaceFailed(path.FullPath, "project", workspace);

            return project;
        }
        catch (Exception ex) when (ex is not ArgumentException and not FileNotFoundException)
        {
            throw new SolutionLoadException($"Failed to load project '{path.FullPath}'.", ex);
        }
    }

    private static void ThrowIfWorkspaceFailed(
        string fullPath,
        string workspaceKind,
        MSBuildWorkspace workspace
    )
    {
        var failures = workspace
            .Diagnostics.Where(d => d.Kind == WorkspaceDiagnosticKind.Failure)
            .ToArray();

        if (failures.Length == 0)
        {
            return;
        }

        var message = string.Join(Environment.NewLine, failures.Select(d => d.Message));
        throw new InvalidOperationException(
            $"Failed to load {workspaceKind} '{fullPath}'.{Environment.NewLine}{message}"
        );
    }
}
