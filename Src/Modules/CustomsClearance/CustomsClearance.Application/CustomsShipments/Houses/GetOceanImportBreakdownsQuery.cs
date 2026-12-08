using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.Houses;

// Shipment type, houses and storage free time for already loaded shipments (one table page, or one shipment).
// Shipments created before types existed have no type and no houses; they are in the result only with a storage free time.
public sealed record GetOceanImportBreakdownsQuery(
    IReadOnlyCollection<CustomsShipment> Shipments)
    : IRequest<IReadOnlyDictionary<Guid, OceanImportBreakdownDto>>;

public sealed record OceanImportBreakdownDto(
    OceanImportShipmentType? ShipmentType,
    IReadOnlyList<OceanImportHouseDto> Houses,
    int? StorageFreeTime);

public sealed record OceanImportHouseDto(
    Guid Id,
    short Ordinal,
    Guid ClientId,
    string? Factory,
    string? AcidNumber,
    string? CertificateNumber,
    string? Track,
    string? CustomsDeclarations,
    string? Hbl,
    string? Commodity,
    string? MissingDocs,
    DateOnly? InspectionDate,
    string? CurrentStage,
    string? LatestUpdate);

public sealed class GetOceanImportBreakdownsQueryHandler(
    IOceanImportHouseRepository oceanImportHouseRepository)
    : IRequestHandler<GetOceanImportBreakdownsQuery, IReadOnlyDictionary<Guid, OceanImportBreakdownDto>>
{
    public async Task<IReadOnlyDictionary<Guid, OceanImportBreakdownDto>> Handle(
        GetOceanImportBreakdownsQuery query,
        CancellationToken ct)
    {
        var shipments = query.Shipments
            .Where(x => x.OceanImportDetails is not null)
            .ToDictionary(x => x.Id);

        var breakdowns = await oceanImportHouseRepository.GetByShipmentIdsAsync(shipments.Keys, ct);

        var storageFreeTimes = await oceanImportHouseRepository.GetStorageFreeTimesAsync(shipments.Keys, ct);

        var result = storageFreeTimes.ToDictionary(
            x => x.Key,
            x => new OceanImportBreakdownDto(null, [], x.Value));

        foreach (var x in breakdowns)
        {
            result[x.ShipmentId] = new OceanImportBreakdownDto(
                x.ShipmentType,
                x.Houses
                    .OrderBy(h => h.Ordinal)
                    .Select(h => h.IsFirst ? FirstHouse(h, shipments[x.ShipmentId]) : OtherHouse(h))
                    .ToList(),
                storageFreeTimes.TryGetValue(x.ShipmentId, out var days) ? days : null);
        }

        return result;
    }

    // The first house lives in the shipment's own columns.
    private static OceanImportHouseDto FirstHouse(OceanImportHouse h, CustomsShipment s)
    {
        var d = s.OceanImportDetails!;

        return new OceanImportHouseDto(
            h.Id, h.Ordinal, s.ClientId, h.Factory, d.AcidNumber, s.CertificateNumber, d.Track, d.CustomsDeclarations,
            d.Hbl, d.Commodity, d.MissingDocs, d.InspectionDate, d.CurrentStage, s.LatestUpdate);
    }

    private static OceanImportHouseDto OtherHouse(OceanImportHouse h) =>
        new(
            h.Id, h.Ordinal, h.ClientId, h.Factory, h.AcidNumber, h.CertificateNumber, h.Track, h.CustomsDeclarations,
            h.Hbl, h.Commodity, h.MissingDocs, h.InspectionDate, h.CurrentStage, h.LatestUpdate);
}
