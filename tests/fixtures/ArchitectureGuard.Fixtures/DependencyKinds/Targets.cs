namespace ArchitectureGuard.Fixtures.DependencyKinds;

// The types the other DependencyKinds fixtures and PartialExample use, each in one place only.

public class Base
{
}

public interface IContract
{
}

public class MarkerAttribute : System.Attribute
{
}

public class FieldValue
{
}

public class Element
{
}

public class Created
{
}

public class Inferred
{
}

public class Helper
{
    public static Inferred Make() => new Inferred();
}

public static class ClassicExtensions
{
    public static void Touch(this Created created)
    {
    }
}

public static class BlockExtensions
{
    extension(Created created)
    {
        public bool IsReady => true;
    }
}

public class TypeOfTarget
{
}

public class Initial
{
}

public class Computed
{
}

public class Declared
{
}

public class Caught : System.Exception
{
}

public class Matched
{
}

public class LocalParameter
{
}

public class LambdaParameter
{
}

public class Limits
{
    public const int Max = 1;
}

public class UsedByInner
{
}

public class UsedByFirstPart
{
}

public class UsedBySecondPart
{
}
