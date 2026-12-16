using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Core.Query;
using ArchitectureGuard.Core.Results;
using ArchitectureGuard.Fluent.Execution;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

public sealed class ArchitectureQueryExecutorTests
{
    [Fact]
    public void Execute_reports_type_failures_with_type_details()
    {
        // Arrange
        var model = new ArchitectureModel(
            [
                new TypeDefinition(
                    "App.Orders.OrderService",
                    "OrderService",
                    "App.Orders",
                    TypeKind.Class,
                    IsPublic: true,
                    IsInternal: false,
                    IsPartial: false,
                    IsSealed: false,
                    IsAbstract: false,
                    IsStatic: false,
                    IsInFileScopedNamespace: true,
                    "App",
                    "Orders/OrderService.cs",
                    Dependencies: [],
                    BaseTypes: [],
                    Interfaces: []
                ),
                new TypeDefinition(
                    "App.Orders.OrderRepository",
                    "OrderRepository",
                    "App.Orders",
                    TypeKind.Class,
                    IsPublic: true,
                    IsInternal: false,
                    IsPartial: false,
                    IsSealed: false,
                    IsAbstract: false,
                    IsStatic: false,
                    IsInFileScopedNamespace: true,
                    "App",
                    "Orders/OrderRepository.cs",
                    Dependencies: [],
                    BaseTypes: [],
                    Interfaces: []
                ),
            ],
            []
        );
        var query = new EntityQuery<TypeDefinition>(
            "unused.slnx",
            EntitySource.Solution,
            [],
            [
                [
                    new RuleDefinition<TypeDefinition>(
                        "HaveNameEndingWith",
                        "Type {Name} did not end with Service",
                        x => x.Name.EndsWith("Service")
                    ),
                ],
            ]
        );

        // Act
        var result = ArchitectureQueryExecutor.Execute(query, EntityDescriptors.Types, _ => model);

        // Assert
        result.EvaluatedCount.ShouldBe(2);
        result.Failures.ShouldHaveSingleItem();
        result
            .Failures[0]
            .ShouldBe(
                new Failure(
                    "Type",
                    "OrderRepository",
                    "App",
                    "Orders/OrderRepository.cs",
                    "HaveNameEndingWith",
                    "Type OrderRepository did not end with Service"
                )
            );
    }

    [Fact]
    public void Execute_reports_namespace_failures_with_namespace_details()
    {
        // Arrange
        var model = new ArchitectureModel(
            [],
            [
                new NamespaceDefinition(
                    "App.Core",
                    NamespaceForm.FileScoped,
                    [],
                    ["App"],
                    ["Core.cs"]
                ),
                new NamespaceDefinition(
                    "App.Infrastructure",
                    NamespaceForm.BlockScoped,
                    [],
                    ["App", "App.Data"],
                    ["Infrastructure.cs", "Repository.cs"]
                ),
            ]
        );
        var query = new EntityQuery<NamespaceDefinition>(
            "unused.slnx",
            EntitySource.Solution,
            [],
            [
                [
                    new RuleDefinition<NamespaceDefinition>(
                        "HaveName",
                        "Namespace {Name} did not equal App.Core",
                        x => x.FullName == "App.Core"
                    ),
                ],
            ]
        );

        // Act
        var result = ArchitectureQueryExecutor.Execute(query, EntityDescriptors.Namespaces, _ =>
            model
        );

        // Assert
        result.EvaluatedCount.ShouldBe(2);
        result.Failures.ShouldHaveSingleItem();
        result
            .Failures[0]
            .ShouldBe(
                new Failure(
                    "Namespace",
                    "App.Infrastructure",
                    "App,App.Data",
                    "Infrastructure.cs",
                    "HaveName",
                    "Namespace App.Infrastructure did not equal App.Core"
                )
            );
    }

    [Fact]
    public void Execute_appends_the_details_of_a_failed_assertion_to_its_message()
    {
        // Arrange
        var model = new ArchitectureModel(
            [],
            [
                new NamespaceDefinition(
                    "App.Core",
                    NamespaceForm.FileScoped,
                    ["App.Core.Order", "App.Core.Customer"],
                    ["App"],
                    ["Core.cs"]
                ),
            ]
        );
        var query = new EntityQuery<NamespaceDefinition>(
            "unused.slnx",
            EntitySource.Solution,
            [],
            [
                [
                    new RuleDefinition<NamespaceDefinition>(
                        "BeEmpty",
                        "Namespace {Name} was not empty",
                        x => x.TypeIds.Count == 0,
                        x => string.Join(", ", x.TypeIds)
                    ),
                ],
            ]
        );

        // Act
        var result = ArchitectureQueryExecutor.Execute(query, EntityDescriptors.Namespaces, _ =>
            model
        );

        // Assert
        result
            .Failures.ShouldHaveSingleItem()
            .Message.ShouldBe(
                "Namespace App.Core was not empty: App.Core.Order, App.Core.Customer"
            );
    }
}
