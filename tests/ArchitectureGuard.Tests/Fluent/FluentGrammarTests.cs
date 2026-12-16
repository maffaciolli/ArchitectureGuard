using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

// Compiles rule chains against the real Fluent assembly, without running them: the fluent types
// must reject an invalid chain at compile time, not at GetResult().
public sealed class FluentGrammarTests
{
    [Theory]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().Or().Or()")]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().Or().And()")]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().And().Or()")]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().And().And()")]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().Or().Should()")]
    [InlineData("Types.FromSolution(Sln).That().Or()")]
    [InlineData("Types.FromSolution(Sln).That().Should()")]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().AreInternal()")]
    [InlineData("Types.FromSolution(Sln).That().AreClasses().GetResult()")]
    [InlineData("Types.FromSolution(Sln).Should().Or()")]
    [InlineData("Types.FromSolution(Sln).Should().GetResult()")]
    [InlineData("Types.FromSolution(Sln).Should().BeClasses().Or().Or()")]
    [InlineData("Types.FromSolution(Sln).Should().BeClasses().Or().GetResult()")]
    [InlineData("Types.FromSolution(Sln).Should().BeClasses().BePublic()")]
    [InlineData("Types.FromSolution(Sln).That().HaveName(\"A\").HaveNameEndingWith(\"B\")")]
    [InlineData(
        "Types.FromSolution(Sln).That().HaveDependencyOn(\"A\").NotHaveDependencyOn(\"B\")"
    )]
    [InlineData(
        "Types.FromSolution(Sln).Should().NotHaveDependencyOn(\"A\").HaveDependencyOn(\"B\")"
    )]
    [InlineData("Types.FromSolution(Sln).That().Inherit(\"A\").ImplementInterface(\"B\")")]
    [InlineData("Types.FromSolution(Sln).That().AreSealed().AreStatic()")]
    [InlineData("Types.FromSolution(Sln).Should().BeAbstract().NotBeSealed()")]
    [InlineData("Namespaces.FromSolution(Sln).That().AreFileScoped().Or().Or()")]
    [InlineData("Namespaces.FromSolution(Sln).Should().HaveName(\"A\").Or().GetResult()")]
    [InlineData("Namespaces.FromSolution(Sln).Should().BeFileScoped().BeBlockScoped()")]
    public void Invalid_chain_does_not_compile(string chain)
    {
        // Arrange

        // Act
        var errors = CompileErrors(chain);

        // Assert
        errors.ShouldBe(["CS1061"]);
    }

    [Theory]
    [InlineData(
        "Types.FromSolution(Sln).That().AreClasses().And().AreInternal().Or().AreInterfaces()"
            + ".Should().BeClasses().Or().BeInterfaces().And().BePublic().GetResult()"
    )]
    [InlineData("Types.FromSolution(Sln).Should().BeClasses().GetResult()")]
    [InlineData(
        "Types.FromSolution(Sln).That().HaveNameStartingWith(\"A\").And().AreClasses()"
            + ".Should().BePublic().GetResult()"
    )]
    [InlineData(
        "Types.FromSolution(Sln).That().HaveDependencyOn(\"A\").Or().NotHaveDependencyOn(\"B\")"
            + ".Should().NotHaveDependencyOn(\"C\").And().HaveDependencyOn(\"D\").GetResult()"
    )]
    [InlineData(
        "Types.FromSolution(Sln).That().Inherit(\"A\").Or().ImplementInterface(\"B\")"
            + ".Should().ImplementInterface(\"C\").And().Inherit(\"D\").GetResult()"
    )]
    [InlineData(
        "Types.FromSolution(Sln).That().AreSealed().Or().AreAbstract().And().AreNotStatic()"
            + ".Or().AreStatic().And().AreNotSealed().And().AreNotAbstract()"
            + ".Should().BeSealed().Or().BeAbstract().And().NotBeStatic()"
            + ".Or().BeStatic().And().NotBeSealed().And().NotBeAbstract().GetResult()"
    )]
    [InlineData(
        "Namespaces.FromSolution(Sln).That().AreFileScoped().Or().HaveName(\"A\")"
            + ".Should().HaveName(\"A\").Or().HaveNameStartingWith(\"B\").GetResult()"
    )]
    [InlineData(
        "Namespaces.FromSolution(Sln).Should().BeFileScoped().Or().BeBlockScoped().GetResult()"
    )]
    public void Valid_chain_compiles(string chain)
    {
        // Arrange

        // Act
        var errors = CompileErrors(chain);

        // Assert
        errors.ShouldBeEmpty();
    }

    // The error ids from compiling the chain as an expression. The test host's trusted platform
    // assemblies include the framework and ArchitectureGuard.Fluent with its dependencies.
    private static string[] CompileErrors(string chain)
    {
        var source = $$"""
            using ArchitectureGuard.Fluent;

            static class Probe
            {
                const string Sln = "unused.slnx";

                static object Run() => {{chain}};
            }
            """;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create(
            "FluentGrammarProbe",
            [CSharpSyntaxTree.ParseText(source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );

        return
        [
            .. compilation
                .GetDiagnostics()
                .Where(x => x.Severity == DiagnosticSeverity.Error)
                .Select(x => x.Id),
        ];
    }
}
