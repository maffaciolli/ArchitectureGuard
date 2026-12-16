using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Fluent.Execution;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Loading;

// Shows which uses of a type count as a dependency. Each test compares only the dependencies
// outside System. The tests read the DependencyKinds fixtures, except the one for names that
// don't bind: that code can't compile, so it stays in memory.
public sealed class DependencyCollectionTests
{
    [Fact]
    public void BuildAsync_collects_types_used_in_declarations_signatures_and_bodies()
    {
        // Arrange
        // DependencyKinds/DeclarationUser.cs.

        // Act
        var dependencies = NonSystemDependencies(FixtureModel, "DeclarationUser");

        // Assert
        dependencies.ShouldBe([
            $"{Kinds}.Base",
            $"{Kinds}.BlockExtensions",
            $"{Kinds}.ClassicExtensions",
            $"{Kinds}.Created",
            $"{Kinds}.Element",
            $"{Kinds}.FieldValue",
            $"{Kinds}.Helper",
            $"{Kinds}.IContract",
            $"{Kinds}.Inferred",
            $"{Kinds}.MarkerAttribute",
            $"{Kinds}.TypeOfTarget",
        ]);
    }

    [Fact]
    public void BuildAsync_collects_types_used_only_in_bodies_and_initializers()
    {
        // Arrange
        // DependencyKinds/BodyUser.cs uses each type in one place only, none of them a member
        // signature.

        // Act
        var dependencies = NonSystemDependencies(FixtureModel, "BodyUser");

        // Assert
        dependencies.ShouldBe([
            $"{Kinds}.Caught",
            $"{Kinds}.Computed",
            $"{Kinds}.Declared",
            $"{Kinds}.Initial",
            $"{Kinds}.LambdaParameter",
            $"{Kinds}.Limits",
            $"{Kinds}.LocalParameter",
            $"{Kinds}.Matched",
        ]);
    }

    [Fact]
    public void BuildAsync_leaves_the_type_and_its_nested_types_out_of_its_dependencies()
    {
        // Arrange
        // DependencyKinds/Outer.cs: Outer uses itself and its nested Inner, which is a type of
        // its own, so what Inner uses is its dependency, not Outer's.

        // Act
        var outer = NonSystemDependencies(FixtureModel, "Outer");
        var inner = NonSystemDependencies(FixtureModel, "Inner");

        // Assert
        outer.ShouldBeEmpty();
        inner.ShouldBe([$"{Kinds}.UsedByInner"]);
    }

    [Fact]
    public void BuildAsync_merges_the_dependencies_of_partial_declarations()
    {
        // Arrange
        // Each part of Partials/PartialExample uses one type.

        // Act
        var dependencies = NonSystemDependencies(FixtureModel, "PartialExample");

        // Assert
        dependencies.ShouldBe([$"{Kinds}.UsedByFirstPart", $"{Kinds}.UsedBySecondPart"]);
    }

    [Fact]
    public void BuildAsync_records_a_dependency_on_a_type_from_a_generated_file()
    {
        // Arrange
        // DependencyKinds/GeneratedFileUser.cs uses NamedByConvention from
        // GeneratedFiles/NamedByConvention.g.cs, a generated file, which is left out of the model
        // but stays in the compilation.

        // Act
        var dependencies = NonSystemDependencies(FixtureModel, "GeneratedFileUser");

        // Assert
        FixtureModel.Types.ShouldNotContain(x => x.Name == "NamedByConvention");
        dependencies.ShouldBe(["ArchitectureGuard.Fixtures.GeneratedFiles.NamedByConvention"]);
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
        var model = await InMemoryModel.BuildAsync(("Subject.cs", source));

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

    private const string Kinds = "ArchitectureGuard.Fixtures.DependencyKinds";

    private static ArchitectureModel FixtureModel =>
        ArchitectureModelCache.Shared.Get(FixturePaths.FixtureSolution);

    private static IEnumerable<string> NonSystemDependencies(
        ArchitectureModel model,
        string typeName
    ) =>
        model
            .Types.Single(x => x.Name == typeName)
            .Dependencies.Where(x => !x.StartsWith("System.", StringComparison.Ordinal));
}
