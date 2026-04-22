using System;
using System.IO;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Scaffolding;

public sealed class ProjectGraphTests
{
    [Fact]
    public void Required_projects_exist()
    {
        // Arrange
        var root = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..")
        );

        // Act
        var coreProjectExists = File.Exists(
            Path.Combine(root, "src", "ArchitectureGuard.Core", "ArchitectureGuard.Core.csproj")
        );
        var roslynProjectExists = File.Exists(
            Path.Combine(root, "src", "ArchitectureGuard.Roslyn", "ArchitectureGuard.Roslyn.csproj")
        );
        var fluentProjectExists = File.Exists(
            Path.Combine(root, "src", "ArchitectureGuard.Fluent", "ArchitectureGuard.Fluent.csproj")
        );

        // Assert
        coreProjectExists.ShouldBeTrue();
        roslynProjectExists.ShouldBeTrue();
        fluentProjectExists.ShouldBeTrue();
    }
}
