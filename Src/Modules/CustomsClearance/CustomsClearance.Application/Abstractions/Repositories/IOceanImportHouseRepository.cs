using CustomsClearance.Domain.Entities;

namespace CustomsClearance.Application.Abstractions.Repositories;

public interface IOceanImportHouseRepository
{
    Task AddAsync(
        OceanImportBreakdown breakdown,
        CancellationToken ct = default);

    Task<OceanImportBreakdown?> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken ct = default);

    Task<IReadOnlyList<OceanImportBreakdown>> GetByShipmentIdsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default);

    // Saves changes made to the houses of a loaded breakdown.
    Task UpdateAsync(
        OceanImportBreakdown breakdown,
        CancellationToken ct = default);

    // Storage free time in days, once per shipment, with or without a shipment type. Becomes a column on
    // OceanImportDetails in the database phase.
    Task<IReadOnlyDictionary<Guid, int>> GetStorageFreeTimesAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default);

    Task SetStorageFreeTimeAsync(
        Guid shipmentId,
        int? storageFreeTime,
        CancellationToken ct = default);

    // Same as the ACID # lookup below, for HB/L.
    Task<IReadOnlyList<Guid>> GetShipmentIdsByHblAsync(
        string hbl,
        CancellationToken ct = default);

    // Shipments with a house that uses this ACID #, active or inactive (the caller checks which are active).
    Task<IReadOnlyList<Guid>> GetShipmentIdsByAcidNumberAsync(
        string acidNumber,
        CancellationToken ct = default);
}
