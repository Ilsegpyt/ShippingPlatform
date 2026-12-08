using CustomsClearance.Domain.Entities;

namespace CustomsClearance.Application.Abstractions.Repositories;

public interface ICustomsClientFactoryRepository
{
    // Every client's factories, ordered by name.
    Task<IReadOnlyList<CustomsClientFactory>> GetAllAsync(CancellationToken ct);

    Task<IReadOnlyList<CustomsClientFactory>> GetByClientIdsAsync(
        IReadOnlyCollection<Guid> clientIds,
        CancellationToken ct);
}
