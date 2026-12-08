using CustomsClearance.Domain.Entities;

namespace CustomsClearance.Application.Abstractions.Repositories;

public interface IOceanImportSupplementaryRepository
{
    Task<OceanImportSupplementary?> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken ct = default);

    // Saves the shipment's record and its houses at once. False when the stored version is not expectedVersion (someone saved first).
    Task<bool> TrySaveAsync(
        OceanImportSupplementary supplementary,
        int expectedVersion,
        CancellationToken ct = default);

    void AddDocsUpdate(OceanImportDocsUpdate update);

    // Newest first.
    Task<IReadOnlyList<OceanImportDocsUpdate>> GetDocsUpdatesAsync(
        IReadOnlyCollection<Guid> houseIds,
        CancellationToken ct = default);
}
