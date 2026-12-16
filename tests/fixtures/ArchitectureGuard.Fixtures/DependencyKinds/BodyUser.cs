namespace ArchitectureGuard.Fixtures.DependencyKinds;

// Uses types only in member bodies and initializers, none of them in a member signature.
public class BodyUser
{
    private readonly object initial = new Initial();

    public object Total => new Computed();

    public void Run(object value, int count = Limits.Max)
    {
        Declared declared;
        try
        {
        }
        catch (Caught)
        {
        }

        if (value is Matched)
        {
        }

        void Local(LocalParameter parameter)
        {
        }

        object lambda = (LambdaParameter parameter) => { };
    }
}
