using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Loading;

// Shows what the model records as a type's base types and interfaces, on models built from
// in-memory sources.
public sealed class TypeHierarchyTests
{
    [Fact]
    public async Task BuildAsync_records_the_base_class_chain_and_every_interface_without_type_arguments()
    {
        // Arrange
        // Repo implements IReadable only through IStore<T>.
        const string source = """
            namespace Lib
            {
                public class Root { }
                public class Repository<T> : Root { }
                public interface IReadable { }
                public interface IStore<T> : IReadable { }
            }

            namespace App
            {
                public class Repo : Lib.Repository<int>, Lib.IStore<int> { }
            }
            """;

        // Act
        var model = await InMemoryModel.BuildAsync(("Repo.cs", source));

        // Assert
        var repo = Type(model, "Repo");
        repo.BaseTypes.ShouldBe(["Lib.Repository", "Lib.Root", "System.Object"]);
        repo.Interfaces.ShouldBe(["Lib.IReadable", "Lib.IStore"]);
    }

    [Fact]
    public async Task BuildAsync_records_no_base_class_for_an_interface()
    {
        // Arrange
        const string source = """
            namespace App
            {
                public interface IReadable { }
                public interface IStore : IReadable { }
                public struct Point : IReadable { }
            }
            """;

        // Act
        var model = await InMemoryModel.BuildAsync(("Types.cs", source));

        // Assert
        var store = Type(model, "IStore");
        store.BaseTypes.ShouldBeEmpty();
        store.Interfaces.ShouldBe(["App.IReadable"]);
        var point = Type(model, "Point");
        point.BaseTypes.ShouldBe(["System.ValueType", "System.Object"]);
        point.Interfaces.ShouldBe(["App.IReadable"]);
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

    private static TypeDefinition Type(ArchitectureModel model, string name) =>
        model.Types.Single(x => x.Name == name);
}
