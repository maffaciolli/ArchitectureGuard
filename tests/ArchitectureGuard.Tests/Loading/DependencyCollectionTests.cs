using System.IO;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Roslyn.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Loading;

// Builds the model from in-memory sources in an AdhocWorkspace, without MSBuild, to show which
// uses of a type count as a dependency. Each test compares only the dependencies outside System.
public sealed class DependencyCollectionTests
{
    [Fact]
    public async Task BuildAsync_collects_types_used_in_declarations_signatures_and_bodies()
    {
        // Arrange
        const string source = """
            using Lib;

            namespace Lib
            {
                public class Base { }
                public interface IContract { }
                public class MarkerAttribute : System.Attribute { }
                public class FieldType { }
                public class Element { }
                public class Created { }
                public class Inferred { }
                public static class Helper { public static Inferred Make() => null; }
                public static class ClassicExtensions { public static void Touch(this Created c) { } }
                public static class BlockExtensions { extension(Created c) { public bool IsReady => true; } }
                public class TypeOfTarget { }
            }

            namespace App
            {
                [Marker]
                public class Subject : Base, IContract
                {
                    private FieldType field;

                    public void Run(System.Collections.Generic.List<Element> elements)
                    {
                        var created = new Created();
                        created.Touch();
                        _ = created.IsReady;
                        var inferred = Helper.Make();
                        _ = typeof(TypeOfTarget);
                    }
                }
            }
            """;

        // Act
        var model = await BuildModel(("Subject.cs", source));

        // Assert
        NonSystemDependencies(model, "Subject")
            .ShouldBe([
                "Lib.Base",
                "Lib.BlockExtensions",
                "Lib.ClassicExtensions",
                "Lib.Created",
                "Lib.Element",
                "Lib.FieldType",
                "Lib.Helper",
                "Lib.IContract",
                "Lib.Inferred",
                "Lib.MarkerAttribute",
                "Lib.TypeOfTarget",
            ]);
    }

    [Fact]
    public async Task BuildAsync_collects_types_used_only_in_bodies_and_initializers()
    {
        // Arrange
        // Each Lib type appears in one place only, none of them a member signature.
        const string source = """
            namespace Lib
            {
                public class Initial { }
                public class Computed { }
                public class Declared { }
                public class Failure : System.Exception { }
                public class Matched { }
                public class LocalParameter { }
                public class LambdaParameter { }
                public static class Limits { public const int Max = 1; }
            }

            namespace App
            {
                public class Subject
                {
                    private readonly object initial = new Lib.Initial();

                    public object Computed => new Lib.Computed();

                    public void Run(object value, int count = Lib.Limits.Max)
                    {
                        Lib.Declared declared;
                        try { } catch (Lib.Failure) { }
                        if (value is Lib.Matched) { }
                        void Local(Lib.LocalParameter parameter) { }
                        object lambda = (Lib.LambdaParameter parameter) => { };
                    }
                }
            }
            """;

        // Act
        var model = await BuildModel(("Subject.cs", source));

        // Assert
        NonSystemDependencies(model, "Subject")
            .ShouldBe([
                "Lib.Computed",
                "Lib.Declared",
                "Lib.Failure",
                "Lib.Initial",
                "Lib.LambdaParameter",
                "Lib.Limits",
                "Lib.LocalParameter",
                "Lib.Matched",
            ]);
    }

    [Fact]
    public async Task BuildAsync_leaves_the_type_and_its_nested_types_out_of_its_dependencies()
    {
        // Arrange
        // Inner is a type of its own, so what it uses is its dependency, not Outer's.
        const string source = """
            namespace App
            {
                public class Outer
                {
                    private Outer self;
                    private Inner inner;

                    public class Inner
                    {
                        private Lib.UsedByInner used;
                    }
                }
            }

            namespace Lib
            {
                public class UsedByInner { }
            }
            """;

        // Act
        var model = await BuildModel(("Outer.cs", source));

        // Assert
        NonSystemDependencies(model, "Outer").ShouldBeEmpty();
        NonSystemDependencies(model, "Inner").ShouldBe(["Lib.UsedByInner"]);
    }

    [Fact]
    public async Task BuildAsync_merges_the_dependencies_of_partial_declarations()
    {
        // Arrange
        const string library = """
            namespace Lib
            {
                public class First { }
                public class Second { }
            }
            """;
        const string firstPart = """
            namespace App;

            public partial class Split
            {
                private Lib.First first;
            }
            """;
        const string secondPart = """
            namespace App;

            public partial class Split
            {
                private Lib.Second second;
            }
            """;

        // Act
        var model = await BuildModel(
            ("Lib.cs", library),
            ("Split.Part1.cs", firstPart),
            ("Split.Part2.cs", secondPart)
        );

        // Assert
        NonSystemDependencies(model, "Split").ShouldBe(["Lib.First", "Lib.Second"]);
    }

    [Fact]
    public async Task BuildAsync_records_a_dependency_on_a_type_from_a_generated_file()
    {
        // Arrange
        // A generated file is left out of the model but stays in the compilation.
        const string generated = """
            namespace Gen
            {
                public class Made { }
            }
            """;
        const string user = """
            namespace App
            {
                public class User
                {
                    private Gen.Made made;
                }
            }
            """;

        // Act
        var model = await BuildModel(("Made.g.cs", generated), ("User.cs", user));

        // Assert
        model.Types.ShouldNotContain(x => x.Name == "Made");
        NonSystemDependencies(model, "User").ShouldBe(["Gen.Made"]);
    }

    [Fact]
    public async Task BuildAsync_records_names_that_do_not_bind_as_they_are_written()
    {
        // Arrange
        // None of Missing, App.Generated, Unbound, Unqualified or Context.Default is declared, as
        // when a source generator, which doesn't run, would declare it. A qualified name is
        // recorded as written, as a type and in front of a member access, and an unbound type
        // reached through a bound member counts too. An unqualified name is recorded as a type
        // only: in an expression it may be a generated member, like Default.
        const string source = """
            namespace Lib
            {
                public class Holder { public static Missing.Held Value => null; }
            }

            namespace App
            {
                public partial class Context { }

                public class Subject
                {
                    private Missing.Qualified.Thing field;
                    private Unbound local;

                    public void Run()
                    {
                        Missing.Statics.Helper.Create();
                        App.Generated.Make();
                        Lib.Holder.Value.Use();
                        Unqualified.Create();
                        _ = Context.Default.Value;
                    }
                }
            }
            """;

        // Act
        var model = await BuildModel(("Subject.cs", source));

        // Assert
        NonSystemDependencies(model, "Subject")
            .ShouldBe([
                "App.Context",
                "App.Generated",
                "Lib.Holder",
                "Missing.Held",
                "Missing.Qualified.Thing",
                "Missing.Statics.Helper",
                "Unbound",
            ]);
    }

    private static async Task<ArchitectureModel> BuildModel(
        params (string Name, string Source)[] documents
    )
    {
        using var workspace = new AdhocWorkspace();
        var project = workspace.AddProject(
            ProjectInfo.Create(
                ProjectId.CreateNewId(),
                VersionStamp.Default,
                "App",
                "App",
                LanguageNames.CSharp,
                compilationOptions: new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary
                ),
                parseOptions: new CSharpParseOptions(LanguageVersion.Latest),
                metadataReferences: FrameworkReferences()
            )
        );
        foreach (var (name, source) in documents)
        {
            project = project
                .AddDocument(name, source, filePath: Path.Combine(ProjectFolder, name))
                .Project;
        }

        return await new ArchitectureModelBuilder().BuildAsync(
            project.Solution,
            TestContext.Current.CancellationToken
        );
    }

    // The test host's trusted platform assemblies, which include the framework.
    private static IEnumerable<MetadataReference> FrameworkReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));

    private static readonly string ProjectFolder = Path.Combine(Path.GetTempPath(), "App");

    private static IEnumerable<string> NonSystemDependencies(
        ArchitectureModel model,
        string typeName
    ) =>
        model
            .Types.Single(x => x.Name == typeName)
            .Dependencies.Where(x => !x.StartsWith("System.", StringComparison.Ordinal));
}
