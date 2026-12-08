using CustomsClearance.Application.Abstractions.Repositories;

namespace CustomsClearance.Application.CustomsShipments.Supplementary;

public static class OceanImportHouseIds
{
    // House ids in order. A shipment created before shipment types existed has no house record:
    // it counts as one house whose id is the shipment id.
    public static async Task<IReadOnlyList<Guid>> GetHouseIdsAsync(
        this IOceanImportHouseRepository repository,
        Guid shipmentId,
        CancellationToken ct)
    {
        var breakdown = await repository.GetByShipmentIdAsync(shipmentId, ct);

        return breakdown is null
            ? [shipmentId]
            : breakdown.Houses.OrderBy(x => x.Ordinal).Select(x => x.Id).ToList();
    }
}
