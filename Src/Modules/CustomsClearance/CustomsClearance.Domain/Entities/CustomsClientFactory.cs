namespace CustomsClearance.Domain.Entities;

// One factory of a client (Customers module id). A client without rows has no factories.
public class CustomsClientFactory
{
    public Guid Id { get; set; }

    public Guid ClientId { get; set; }

    public string Name { get; set; } = null!;
}
