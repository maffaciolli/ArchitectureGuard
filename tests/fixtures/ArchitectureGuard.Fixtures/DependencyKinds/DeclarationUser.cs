using System.Collections.Generic;

namespace ArchitectureGuard.Fixtures.DependencyKinds;

// Uses types in an attribute, the base list, a field, a parameter and the body.
[Marker]
public class DeclarationUser : Base, IContract
{
    private FieldValue field;

    public void Run(List<Element> elements)
    {
        var created = new Created();
        created.Touch();
        _ = created.IsReady;
        var inferred = Helper.Make();
        _ = typeof(TypeOfTarget);
    }
}
