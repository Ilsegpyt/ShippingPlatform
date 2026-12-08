using BuildingBlocks.Application;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.Supplementary;

public sealed record GetOceanImportSupplementaryQuery(
    Guid ShipmentId)
    : IRequest<Result<OceanImportSupplementaryDto>>;

public sealed record OceanImportSupplementaryDto(
    Guid ShipmentId,
    int Version,
    DateTime? UpdatedAtUtc,
    string? UpdatedBy,
    string? Incoterms,
    string? Pol,
    DateOnly? CustomsStartDate,
    DateOnly? CustomsReleasedDate,
    int? TotalCustomsDays,
    DateOnly? DeliverToFactoryDate,
    DateOnly? DthcPaidDate,
    IReadOnlyList<OceanImportHouseSupplementaryDto> Houses); // Every house, also when nothing is saved yet

public sealed record OceanImportHouseSupplementaryDto(
    Guid HouseId,
    string? Shipper,
    string? Invoice,
    decimal? CiValueUsd,
    string? ReceivedDocs,
    DateOnly? ReceivedForm4Date,
    string? UnreceivedDocs,
    IReadOnlyList<OceanImportDocsUpdateDto> DocsUpdates); // Newest first

public sealed record OceanImportDocsUpdateDto(
    Guid Id,
    string UpdateText,
    DateTime UpdatedAtUtc,
    string UpdatedBy);

public sealed class GetOceanImportSupplementaryQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    IOceanImportHouseRepository oceanImportHouseRepository,
    IOceanImportSupplementaryRepository supplementaryRepository)
    : IRequestHandler<GetOceanImportSupplementaryQuery, Result<OceanImportSupplementaryDto>>
{
    public async Task<Result<OceanImportSupplementaryDto>> Handle(
        GetOceanImportSupplementaryQuery query,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetByIdAsync(query.ShipmentId, ct);

        if (shipment is not { ReportType: ReportType.OceanImport })
            return Result.Failure<OceanImportSupplementaryDto>("Ocean Import shipment was not found.");

        var houseIds = await oceanImportHouseRepository.GetHouseIdsAsync(shipment.Id, ct);
        var saved = await supplementaryRepository.GetByShipmentIdAsync(shipment.Id, ct)
            ?? new OceanImportSupplementary { ShipmentId = shipment.Id };
        var docsUpdates = (await supplementaryRepository.GetDocsUpdatesAsync(shipment.Id, ct))
            .ToLookup(x => x.HouseId, x => new OceanImportDocsUpdateDto(x.Id, x.UpdateText, x.UpdatedAtUtc, x.UpdatedBy));

        var houses = houseIds
            .Select(id =>
            {
                var h = saved.Houses.FirstOrDefault(x => x.HouseId == id);

                return new OceanImportHouseSupplementaryDto(
                    id, h?.Shipper, h?.Invoice, h?.CiValueUsd, h?.ReceivedDocs, h?.ReceivedForm4Date,
                    h?.UnreceivedDocs, docsUpdates[id].ToList());
            })
            .ToList();

        return Result.Success(new OceanImportSupplementaryDto(
            shipment.Id, saved.Version, saved.UpdatedAtUtc, saved.UpdatedBy, saved.Incoterms, saved.Pol,
            saved.CustomsStartDate, saved.CustomsReleasedDate, saved.TotalCustomsDays, saved.DeliverToFactoryDate,
            saved.DthcPaidDate, houses));
    }
}
