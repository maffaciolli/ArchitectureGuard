namespace ArchitectureGuard.Fixtures.GenericHierarchy;

// Repo has a generic base class and implements IReadable only through IStore<T>.

public class Root
{
}

public class Repository<T> : Root
{
}

public interface IReadable
{
}

public interface IStore<T> : IReadable
{
}

public class Repo : Repository<int>, IStore<int>
{
}
