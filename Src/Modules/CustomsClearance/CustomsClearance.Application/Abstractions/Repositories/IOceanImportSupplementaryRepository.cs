using CustomsClearance.Domain.Entities;

namespace CustomsClearance.Application.Abstractions.Repositories;

public interface IOceanImportSupplementaryRepository
{
    Task<OceanImportSupplementary?> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken ct = default);

    // Adds or replaces the shipment's record. False when the stored version is not expectedVersion (someone saved first).
    Task<bool> TrySaveAsync(
        OceanImportSupplementary supplementary,
        int expectedVersion,
        CancellationToken ct = default);

    Task AddDocsUpdateAsync(
        OceanImportDocsUpdate update,
        CancellationToken ct = default);

    // All houses of the shipment, newest first.
    Task<IReadOnlyList<OceanImportDocsUpdate>> GetDocsUpdatesAsync(
        Guid shipmentId,
        CancellationToken ct = default);
}
