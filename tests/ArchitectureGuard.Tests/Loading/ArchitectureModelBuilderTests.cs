using System.Linq;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Roslyn.Loading;
using ArchitectureGuard.Roslyn.Model;
using ArchitectureGuard.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Loading;

public sealed class ArchitectureModelBuilderTests
{
    [Fact]
    public async Task BuildAsync_extracts_type_kinds_namespace_forms_and_partial_metadata()
    {
        // Arrange
        var solution = await new SolutionLoader().OpenSolutionAsync(
            FixturePaths.FixtureSolution,
            TestContext.Current.CancellationToken
        );
        var builder = new ArchitectureModelBuilder();

        // Act
        ArchitectureModel model = await builder.BuildAsync(
            solution,
            TestContext.Current.CancellationToken
        );

        // Assert
        var internalClass = model.Types.Single(x =>
            x.Name == "InternalClass" && x.Kind == TypeKind.Class && x.IsInternal
        );
        internalClass.Id.ShouldNotBeNullOrWhiteSpace();
        internalClass.IsInFileScopedNamespace.ShouldBeTrue();

        var internalService = model.Types.Single(x =>
            x.Name == "InternalService" && x.Kind == TypeKind.Interface && x.IsInternal
        );
        internalService.Id.ShouldNotBeNullOrWhiteSpace();
        internalService.IsInFileScopedNamespace.ShouldBeTrue();

        var userRecord = model.Types.Single(x =>
            x.Name == "UserRecord" && x.Kind == TypeKind.Record
        );
        userRecord.Id.ShouldNotBeNullOrWhiteSpace();
        userRecord.IsInFileScopedNamespace.ShouldBeTrue();

        var valueId = model.Types.Single(x =>
            x.Name == "ValueId" && x.Kind == TypeKind.RecordStruct
        );
        valueId.Id.ShouldNotBeNullOrWhiteSpace();
        valueId.IsInFileScopedNamespace.ShouldBeTrue();

        var plainStruct = model.Types.Single(x => x.Name == "PlainStruct");
        plainStruct.Kind.ShouldBe(TypeKind.Struct);

        var partialExample = model.Types.Single(x => x.Name == "PartialExample" && x.IsPartial);
        partialExample.Id.ShouldNotBeNullOrWhiteSpace();
        partialExample.IsInFileScopedNamespace.ShouldBeTrue();

        var fileScopedType = model.Types.Single(x =>
            x.Name == "FileScopedType" && x.IsInFileScopedNamespace
        );
        fileScopedType.IsInFileScopedNamespace.ShouldBeTrue();

        var fileScopedNamespace = model.Namespaces.Single(x =>
            x.FullName == "ArchitectureGuard.Fixtures.FileScoped"
            && x.Form == NamespaceForm.FileScoped
        );
        fileScopedNamespace.TypeIds.Count.ShouldBe(1);
        fileScopedNamespace.DocumentPaths.ShouldContain(path =>
            path != null && path.EndsWith("FileScopedType.cs")
        );

        model.Namespaces.ShouldContain(x =>
            x.FullName == "ArchitectureGuard.Fixtures.BlockScoped"
            && x.Form == NamespaceForm.BlockScoped
        );
    }

    [Fact]
    public async Task BuildAsync_indexes_the_class_around_an_extension_block_but_not_the_block()
    {
        // Arrange
        var solution = await new SolutionLoader().OpenSolutionAsync(
            FixturePaths.FixtureSolution,
            TestContext.Current.CancellationToken
        );
        var builder = new ArchitectureModelBuilder();

        // Act
        var model = await builder.BuildAsync(solution, TestContext.Current.CancellationToken);

        // Assert
        var extensionNamespaceTypes = model
            .Types.Where(x => x.Namespace == "ArchitectureGuard.Fixtures.Extensions")
            .ToArray();
        extensionNamespaceTypes.ShouldHaveSingleItem();
        extensionNamespaceTypes[0].Name.ShouldBe("StringExtensions");
        extensionNamespaceTypes[0].Kind.ShouldBe(TypeKind.Class);
    }
}
