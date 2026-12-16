using ArchitectureGuard.Fixtures.Dependencies.Infrastructure;

namespace ArchitectureGuard.Fixtures.Dependencies.Domain;

// Uses Infrastructure only inside a method body.
public class OrderService
{
    public void Place(Order order)
    {
        var repository = new SqlRepository();
        repository.Save(order);
    }
}
