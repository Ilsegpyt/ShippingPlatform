using System.Collections.Concurrent;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

// PROTOTYPE storage (registered as a singleton): everything here is lost when the API restarts.
// Replace with an EF repository and a migration once the fields are approved.
public sealed class InMemoryOceanImportHouseRepository : IOceanImportHouseRepository
{
    private readonly ConcurrentDictionary<Guid, OceanImportBreakdown> breakdowns = new();
    private readonly ConcurrentDictionary<Guid, int> storageFreeTimes = new();

    public Task AddAsync(
        OceanImportBreakdown breakdown,
        CancellationToken ct = default)
    {
        breakdowns[breakdown.ShipmentId] = breakdown;

        return Task.CompletedTask;
    }

    public Task<OceanImportBreakdown?> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken ct = default)
    {
        return Task.FromResult(breakdowns.GetValueOrDefault(shipmentId));
    }

    public Task<IReadOnlyList<OceanImportBreakdown>> GetByShipmentIdsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default)
    {
        IReadOnlyList<OceanImportBreakdown> found = shipmentIds
            .Select(id => breakdowns.GetValueOrDefault(id))
            .OfType<OceanImportBreakdown>()
            .ToList();

        return Task.FromResult(found);
    }

    // The loaded objects are the stored ones, so they are already up to date.
    public Task UpdateAsync(
        OceanImportBreakdown breakdown,
        CancellationToken ct = default) => AddAsync(breakdown, ct);

    public Task<IReadOnlyDictionary<Guid, int>> GetStorageFreeTimesAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default)
    {
        var found = new Dictionary<Guid, int>();

        foreach (var id in shipmentIds)
        {
            if (storageFreeTimes.TryGetValue(id, out var days))
                found[id] = days;
        }

        return Task.FromResult<IReadOnlyDictionary<Guid, int>>(found);
    }

    public Task SetStorageFreeTimeAsync(
        Guid shipmentId,
        int? storageFreeTime,
        CancellationToken ct = default)
    {
        if (storageFreeTime is { } days)
            storageFreeTimes[shipmentId] = days;
        else
            storageFreeTimes.TryRemove(shipmentId, out _);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> GetShipmentIdsByHblAsync(
        string hbl,
        CancellationToken ct = default)
    {
        IReadOnlyList<Guid> ids = breakdowns.Values
            .Where(x => x.Houses.Any(h => string.Equals(h.Hbl, hbl, StringComparison.OrdinalIgnoreCase)))
            .Select(x => x.ShipmentId)
            .ToList();

        return Task.FromResult(ids);
    }

    public Task<IReadOnlyList<Guid>> GetShipmentIdsByAcidNumberAsync(
        string acidNumber,
        CancellationToken ct = default)
    {
        IReadOnlyList<Guid> ids = breakdowns.Values
            .Where(x => x.Houses.Any(h => h.AcidNumber == acidNumber))
            .Select(x => x.ShipmentId)
            .ToList();

        return Task.FromResult(ids);
    }
}
