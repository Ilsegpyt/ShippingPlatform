using System.Collections.Concurrent;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

// PROTOTYPE storage (registered as a singleton): everything here is lost when the API restarts.
// Replace with an EF repository and a migration once the fields are approved.
public sealed class InMemoryOceanImportSupplementaryRepository : IOceanImportSupplementaryRepository
{
    private readonly ConcurrentDictionary<Guid, OceanImportSupplementary> records = new();
    private readonly ConcurrentQueue<OceanImportDocsUpdate> docsUpdates = new();
    private readonly Lock saveLock = new();

    public Task<OceanImportSupplementary?> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken ct = default)
    {
        return Task.FromResult(records.GetValueOrDefault(shipmentId));
    }

    public Task<bool> TrySaveAsync(
        OceanImportSupplementary supplementary,
        int expectedVersion,
        CancellationToken ct = default)
    {
        lock (saveLock)
        {
            var currentVersion = records.GetValueOrDefault(supplementary.ShipmentId)?.Version ?? 0;

            if (currentVersion != expectedVersion)
                return Task.FromResult(false);

            supplementary.Version = expectedVersion + 1;
            records[supplementary.ShipmentId] = supplementary;

            return Task.FromResult(true);
        }
    }

    public Task AddDocsUpdateAsync(
        OceanImportDocsUpdate update,
        CancellationToken ct = default)
    {
        docsUpdates.Enqueue(update);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OceanImportDocsUpdate>> GetDocsUpdatesAsync(
        Guid shipmentId,
        CancellationToken ct = default)
    {
        IReadOnlyList<OceanImportDocsUpdate> found = docsUpdates
            .Where(x => x.ShipmentId == shipmentId)
            .Reverse()
            .ToList();

        return Task.FromResult(found);
    }
}
