using System.Linq;
using ArchitectureGuard.Core.Model;

namespace ArchitectureGuard.Fluent.Execution;

internal static class EntityDescriptors
{
    public static readonly EntityDescriptor<TypeDefinition> Types = new(
        "Type",
        model => model.Types,
        type => type.Id,
        type => type.Name,
        type => type.ProjectName,
        type => type.DocumentPath
    );

    public static readonly EntityDescriptor<NamespaceDefinition> Namespaces = new(
        "Namespace",
        model => model.Namespaces,
        ns => ns.FullName,
        ns => ns.FullName,
        ns => string.Join(",", ns.ProjectNames),
        ns => ns.DocumentPaths.FirstOrDefault()
    );
}
