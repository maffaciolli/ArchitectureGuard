using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Fluent.Execution;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Loading;

// Shows what the model records as a type's base types and interfaces. The tests read the fixture
// solution, except the one for bases that don't bind: that code can't compile, so it stays in
// memory.
public sealed class TypeHierarchyTests
{
    [Fact]
    public void BuildAsync_records_the_base_class_chain_and_every_interface_without_type_arguments()
    {
        // Arrange
        // GenericHierarchy/Repo.cs: Repo inherits Repository<int>, and implements IReadable only
        // through IStore<int>.

        // Act
        var repo = FixtureType("Repo");

        // Assert
        repo.BaseTypes.ShouldBe([$"{Generic}.Repository", $"{Generic}.Root", "System.Object"]);
        repo.Interfaces.ShouldBe([$"{Generic}.IReadable", $"{Generic}.IStore"]);
    }

    [Fact]
    public void BuildAsync_records_no_base_class_for_an_interface()
    {
        // Arrange
        // ICommandHandler extends IHandler; the record struct ValueId implements IEquatable<ValueId>.

        // Act
        var commandHandler = FixtureType("ICommandHandler");
        var valueId = FixtureType("ValueId");

        // Assert
        commandHandler.BaseTypes.ShouldBeEmpty();
        commandHandler.Interfaces.ShouldBe(["ArchitectureGuard.Fixtures.Hierarchy.IHandler"]);
        valueId.BaseTypes.ShouldBe(["System.ValueType", "System.Object"]);
        valueId.Interfaces.ShouldBe(["System.IEquatable"]);
    }

    [Fact]
    public async Task BuildAsync_records_bases_that_do_not_bind_as_they_are_written()
    {
        // Arrange
        // Nothing in Gen is declared, as when a source generator, which doesn't run, would
        // declare it. Roslyn takes an unbound first base of a class for its base class, even when
        // the generator would declare an interface, as Gen.IOnly suggests.
        const string source = """
            namespace App
            {
                public class Both : Gen.Base, Gen.IThing { }
                public class OnlyOne : Gen.IOnly { }
            }
            """;

        // Act
        var model = await InMemoryModel.BuildAsync(("Types.cs", source));

        // Assert
        var both = Type(model, "Both");
        both.BaseTypes.ShouldBe(["Gen.Base"]);
        both.Interfaces.ShouldBe(["Gen.IThing"]);
        var onlyOne = Type(model, "OnlyOne");
        onlyOne.BaseTypes.ShouldBe(["Gen.IOnly"]);
        onlyOne.Interfaces.ShouldBeEmpty();
    }

    private const string Generic = "ArchitectureGuard.Fixtures.GenericHierarchy";

    private static TypeDefinition FixtureType(string name) =>
        Type(ArchitectureModelCache.Shared.Get(FixturePaths.FixtureSolution), name);

    private static TypeDefinition Type(ArchitectureModel model, string name) =>
        model.Types.Single(x => x.Name == name);
}
