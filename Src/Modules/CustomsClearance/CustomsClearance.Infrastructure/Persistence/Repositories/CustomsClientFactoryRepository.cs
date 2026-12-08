using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

public sealed class CustomsClientFactoryRepository(CustomsClearanceDbContext dbContext)
    : ICustomsClientFactoryRepository
{
    public async Task<IReadOnlyList<CustomsClientFactory>> GetAllAsync(CancellationToken ct) =>
        await dbContext.CustomsClientFactories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CustomsClientFactory>> GetByClientIdsAsync(
        IReadOnlyCollection<Guid> clientIds,
        CancellationToken ct) =>
        await dbContext.CustomsClientFactories
            .AsNoTracking()
            .Where(x => clientIds.Contains(x.ClientId))
            .ToListAsync(ct);
}
