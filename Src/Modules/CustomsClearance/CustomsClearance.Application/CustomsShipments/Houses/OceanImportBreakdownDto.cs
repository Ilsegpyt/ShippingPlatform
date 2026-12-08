using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.CustomsShipments.Houses;

// Shipment type, houses and storage free time of an Ocean Import shipment loaded with its houses.
// Shipments created before types existed have no type; their single house is the shipment's own fields, so none are listed.
public sealed record OceanImportBreakdownDto(
    OceanImportShipmentType? ShipmentType,
    IReadOnlyList<OceanImportHouseDto> Houses,
    int? StorageFreeTime)
{
    public static OceanImportBreakdownDto? From(CustomsShipment shipment)
    {
        if (shipment.OceanImportDetails is not { } details)
            return null;

        return new OceanImportBreakdownDto(
            details.ShipmentType,
            details.ShipmentType is null
                ? []
                : shipment.Houses
                    .OrderBy(h => h.Ordinal)
                    .Select(h => new OceanImportHouseDto(
                        h.Id, h.Ordinal, h.ClientId, h.Factory?.Name, h.AcidNumber, h.CertificateNumber, h.Track,
                        h.CustomsDeclarations, h.Hbl, h.Commodity, h.MissingDocs, h.InspectionDate, h.CurrentStage,
                        h.LatestUpdate))
                    .ToList(),
            details.StorageFreeTime);
    }
}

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
