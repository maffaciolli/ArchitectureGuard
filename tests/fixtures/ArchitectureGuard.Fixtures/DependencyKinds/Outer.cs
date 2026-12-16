namespace ArchitectureGuard.Fixtures.DependencyKinds;

// Inner is a type of its own, so what it uses is its dependency, not Outer's.
public class Outer
{
    private Outer self;
    private Inner inner;

    public class Inner
    {
        private UsedByInner used;
    }
}
