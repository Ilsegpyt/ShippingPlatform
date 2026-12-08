using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.CreateCustomsShipment;

public sealed class CreateCustomsShipmentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    IOceanImportHouseRepository oceanImportHouseRepository,
    ICustomsClientFactoryRepository customsClientFactoryRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser)
    : IRequestHandler<CreateCustomsShipmentCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(
        CreateCustomsShipmentCommand cmd,
        CancellationToken ct)
    {
        var shipment = new CustomsShipment
        {
            ReportType = cmd.ReportType,
            ClientId = cmd.ClientId,
            Status = CustomsShipmentStatus.Open,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = currentUser.UserId == Guid.Empty ? null : currentUser.UserId.ToString(),
            CreatedByName = await CustomsShipmentLocks.UserNameAsync(currentUser, ct) is { Length: > 0 } name
                ? name.Trim()
                : "User"
        };

        OceanImportBreakdown? breakdown = null;

        switch (cmd.ReportType)
        {
            case ReportType.OceanImport:
            {
                var d = cmd.OceanImportDetails!;
                var acidNumber = d.AcidNumber.Trim();
                var mbl = d.Mbl.Trim();

                var isConsolidation = d.ShipmentType == OceanImportShipmentType.Consolidation;
                var houses = isConsolidation
                    ? d.Houses!
                    : [new CreateOceanImportHouse(cmd.ClientId, d.Factory, acidNumber)];

                if (await FactoryErrorAsync(houses, ct) is { } factoryError)
                    return Result.Failure<Guid>(factoryError);

                foreach (var house in houses)
                {
                    if (await AcidNumberExistsAsync(house.AcidNumber.Trim(), ct))
                        return Result.Failure<Guid>(isConsolidation
                            ? $"ACID # {house.AcidNumber.Trim()} already exists in Ocean import."
                            : "ACID # already exists in Ocean import.");
                }

                if (await customsShipmentRepository.MblExistsAsync(mbl, ct))
                    return Result.Failure<Guid>("MB/L already exists in Ocean import.");

                shipment.OceanImportDetails = new OceanImportDetails
                {
                    ClearanceType = d.ClearanceType,
                    AcidNumber = acidNumber,
                    Mbl = mbl,
                    EtaDate = d.EtaDate
                };

                breakdown = new OceanImportBreakdown
                {
                    ShipmentType = d.ShipmentType,
                    Houses = houses
                        .Select((house, index) => new OceanImportHouse
                        {
                            Id = Guid.NewGuid(),
                            Ordinal = (short)(index + 1),
                            ClientId = house.ClientId,
                            Factory = string.IsNullOrWhiteSpace(house.Factory) ? null : house.Factory.Trim(),
                            AcidNumber = house.AcidNumber.Trim()
                        })
                        .ToList()
                };
                break;
            }

            case ReportType.OceanExport:
            {
                var d = cmd.OceanExportDetails!;
                var bookingNumber = d.BookingNumber.Trim();
                var commercialInvoiceNumber = d.CommercialInvoiceNumber.Trim();

                if (await customsShipmentRepository.BookingNumberExistsAsync(bookingNumber, ct))
                    return Result.Failure<Guid>("Booking number already exists in Ocean export.");

                if (await customsShipmentRepository.OceanExportCommercialInvoiceNumberExistsAsync(commercialInvoiceNumber, ct))
                    return Result.Failure<Guid>("Commercial invoice # already exists in Ocean export.");

                shipment.OceanExportDetails = new OceanExportDetails
                {
                    CertificationType = d.CertificationType,
                    ClearanceType = d.ClearanceType,
                    Pol = d.Pol.Trim(),
                    Pod = d.Pod.Trim(),
                    BookingNumber = bookingNumber,
                    CommercialInvoiceNumber = commercialInvoiceNumber,
                    NumberOfContainers = d.NumberOfContainers
                };
                break;
            }

            case ReportType.Domestic:
            {
                var d = cmd.DomesticImportDetails!;
                var commercialInvoiceNumber = d.CommercialInvoiceNumber.Trim();

                if (await customsShipmentRepository.DomesticCommercialInvoiceNumberExistsAsync(commercialInvoiceNumber, ct))
                    return Result.Failure<Guid>("Commercial invoice # already exists in Domestic import.");

                shipment.DomesticImportDetails = new DomesticImportDetails
                {
                    CommercialInvoiceNumber = commercialInvoiceNumber,
                    NumberOfPieces = d.NumberOfPieces
                };
                break;
            }

            default:
                return Result.Failure<Guid>("Unknown report type.");
        }

        customsShipmentRepository.Add(shipment);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        if (breakdown is not null)
        {
            breakdown.ShipmentId = shipment.Id;
            breakdown.Houses.ForEach(h => h.ShipmentId = shipment.Id);
            await oceanImportHouseRepository.AddAsync(breakdown, ct);
        }

        return Result.Success(shipment.Id);
    }

    // A client with factories needs one of them; any other client has none. Null when every house is valid.
    private async Task<string?> FactoryErrorAsync(
        IReadOnlyList<CreateOceanImportHouse> houses,
        CancellationToken ct)
    {
        var clientIds = houses.Select(x => x.ClientId).Distinct().ToArray();
        var factories = (await customsClientFactoryRepository.GetByClientIdsAsync(clientIds, ct))
            .ToLookup(x => x.ClientId, x => x.Name);

        foreach (var house in houses)
        {
            var factory = house.Factory?.Trim();

            if (!factories.Contains(house.ClientId))
            {
                if (!string.IsNullOrEmpty(factory))
                    return $"Factory {factory} does not belong to the chosen client, which has no factories.";
            }
            else if (!factories[house.ClientId].Contains(factory))
                return "Choose one of the client's factories: " + string.Join(", ", factories[house.ClientId].Order()) + ".";
        }

        return null;
    }

    // Checks the saved shipments (first house) and every other house. Inactive shipments do not block reuse.
    private async Task<bool> AcidNumberExistsAsync(string acidNumber, CancellationToken ct)
    {
        if (await customsShipmentRepository.AcidNumberExistsAsync(acidNumber, ct))
            return true;

        foreach (var shipmentId in await oceanImportHouseRepository.GetShipmentIdsByAcidNumberAsync(acidNumber, ct))
        {
            if (await customsShipmentRepository.ExistsAsync(shipmentId, ct))
                return true;
        }

        return false;
    }
}
