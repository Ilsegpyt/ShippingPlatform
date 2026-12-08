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

                var clientIds = houses.Select(x => x.ClientId).Distinct().ToArray();
                var factories = await customsClientFactoryRepository.GetByClientIdsAsync(clientIds, ct);

                if (FactoryError(houses, factories) is { } factoryError)
                    return Result.Failure<Guid>(factoryError);

                var acidNumbers = houses.Select(x => x.AcidNumber.Trim()).ToArray();
                if (await customsShipmentRepository.FindExistingAcidNumberAsync(acidNumbers, ct) is { } existingAcid)
                    return Result.Failure<Guid>(isConsolidation
                        ? $"ACID # {existingAcid} already exists in Ocean import."
                        : "ACID # already exists in Ocean import.");

                if (await customsShipmentRepository.MblExistsAsync(mbl, ct))
                    return Result.Failure<Guid>("MB/L already exists in Ocean import.");

                shipment.OceanImportDetails = new OceanImportDetails
                {
                    ShipmentType = d.ShipmentType,
                    ClearanceType = d.ClearanceType,
                    Mbl = mbl,
                    EtaDate = d.EtaDate
                };

                shipment.Houses = houses
                    .Select((house, index) => new OceanImportHouse
                    {
                        Ordinal = (short)(index + 1),
                        ClientId = house.ClientId,
                        FactoryId = factories
                            .FirstOrDefault(x => x.ClientId == house.ClientId && x.Name == house.Factory?.Trim())?.Id,
                        AcidNumber = house.AcidNumber.Trim()
                    })
                    .ToList();

                shipment.CopyFirstHouseToShipment();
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

        return Result.Success(shipment.Id);
    }

    // A client with factories needs one of them; any other client has none. Null when every house is valid.
    private static string? FactoryError(
        IReadOnlyList<CreateOceanImportHouse> houses,
        IReadOnlyList<CustomsClientFactory> clientFactories)
    {
        var factories = clientFactories.ToLookup(x => x.ClientId, x => x.Name);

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
}
