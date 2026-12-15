using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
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
            throw new ArgumentException("Expected a .sln path.", nameof(solutionPath));
        }

        if (!File.Exists(path.FullPath))
        {
            throw new FileNotFoundException("Solution file was not found.", path.FullPath);
        }

        try
        {
            MSBuildLocatorBootstrapper.EnsureRegistered();

            using var workspace = MSBuildWorkspace.Create();
            var solution = Path.GetExtension(path.FullPath)
                .Equals(".slnx", StringComparison.OrdinalIgnoreCase)
                ? await OpenSolutionXmlAsync(path.FullPath, workspace, cancellationToken)
                : await workspace.OpenSolutionAsync(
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

        try
        {
            MSBuildLocatorBootstrapper.EnsureRegistered();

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

    private static async Task<Solution> OpenSolutionXmlAsync(
        string solutionPath,
        MSBuildWorkspace workspace,
        CancellationToken cancellationToken
    )
    {
        // MSBuildWorkspace hands .slnx files to the in-process MSBuild, and the Microsoft.Build
        // that Roslyn 4.14 brings in (17.7) only parses .sln, so .slnx is read here. Projects
        // can sit directly under <Solution> or inside <Folder> elements.
        var solutionDirectory = Path.GetDirectoryName(solutionPath)!;
        var document = XDocument.Load(solutionPath);
        var projectPaths =
            document
                .Root?.Descendants("Project")
                .Select(element => element.Attribute("Path")?.Value)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => Path.GetFullPath(Path.Combine(solutionDirectory, path!)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
            ?? [];

        if (projectPaths.Count == 0)
        {
            throw new InvalidOperationException(
                $"Solution '{solutionPath}' does not contain any project entries."
            );
        }

        foreach (var projectPath in projectPaths)
        {
            if (!File.Exists(projectPath))
            {
                throw new FileNotFoundException(
                    "Project file referenced by solution was not found.",
                    projectPath
                );
            }

            await workspace.OpenProjectAsync(projectPath, cancellationToken: cancellationToken);
            ThrowIfWorkspaceFailed(projectPath, "project", workspace);
        }

        return workspace.CurrentSolution;
    }
}
