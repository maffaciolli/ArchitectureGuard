using ArchitectureGuard.Fixtures.Dependencies.InfrastructureTools;

namespace ArchitectureGuard.Fixtures.Dependencies.Domain;

// Uses InfrastructureTools, which a rule about Infrastructure must not match.
public class OrderReport
{
    public string Render(Order order) => SqlFormatter.Format(order.ToString());
}
