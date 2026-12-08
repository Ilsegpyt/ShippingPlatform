using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Application.CustomsShipments.CloseCustomsShipment;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.UpdateCustomsShipment;

public sealed class UpdateCustomsShipmentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<UpdateCustomsShipmentCommand, Result>
{
    public async Task<Result> Handle(
        UpdateCustomsShipmentCommand cmd,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        if (shipment is null)
            return Result.Failure("Customs shipment was not found.");

        if (shipment.Status == CustomsShipmentStatus.Closed)
            return Result.Failure("Closed customs shipments are read-only.");

        // Soft lock: another user's active lock blocks the save (the API answers 409 Conflict).
        var now = clock.GetUtcNow().UtcDateTime;
        if (CustomsShipmentLocks.IsLockedByOther(shipment, currentUser.UserId, now))
            return Result.Failure(CustomsShipmentLocks.ConflictError("save", shipment));

        // ---------- Header (table-editable) ----------
        var shipmentNumber = Clean(cmd.ShipmentNumber);
        var certificateNumber = Clean(cmd.CertificateNumber);

        var numbersError = shipment.ReportType == ReportType.OceanImport
            ? await OceanImportNumbersErrorAsync(shipment, shipmentNumber, certificateNumber, cmd, ct)
            : await NumbersErrorAsync(shipment, shipmentNumber, certificateNumber, ct);

        if (numbersError is not null)
            return Result.Failure(numbersError);

        shipment.ShipmentNumber = shipmentNumber;

        if (shipment.ReportType == ReportType.OceanImport)
            shipment.Houses.Single(x => x.IsFirst).CertificateNumber = certificateNumber;
        else
            shipment.CertificateNumber = certificateNumber;

        // ---------- Details ----------
        var detailsResult = shipment.ReportType switch
        {
            ReportType.OceanImport => await UpdateOceanImportAsync(shipment, cmd, ct),
            ReportType.OceanExport => UpdateOceanExport(shipment, cmd),
            ReportType.Domestic => UpdateDomesticImport(shipment, cmd),
            _ => Result.Failure("Unknown report type.")
        };

        if (detailsResult.IsFailure)
            return detailsResult;

        if (shipment.ReportType == ReportType.OceanImport)
            shipment.CopyFirstHouseToShipment();

        // The editor's lock ends with the save.
        if (shipment.LockedByUserId == currentUser.UserId)
            shipment.ReleaseLock();

        // Ocean import closes automatically once the stage (of every house) reaches port release.
        if (shipment.ReportType == ReportType.OceanImport &&
            shipment.Houses.All(x => OceanImportStage.ClosesShipment(x.CurrentStage)))
            await CustomsShipmentClosing.CloseAsync(shipment, currentUser, now, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private async Task<string?> NumbersErrorAsync(
        CustomsShipment shipment,
        string? shipmentNumber,
        string? certificateNumber,
        CancellationToken ct)
    {
        if (shipmentNumber is not null &&
            await customsShipmentRepository.ShipmentNumberExistsAsync(shipment.ReportType, shipmentNumber, shipment.Id, ct))
            return "Shipment # already exists in this report.";

        if (certificateNumber is not null &&
            await customsShipmentRepository.CertificateNumberExistsAsync(shipment.ReportType, certificateNumber, shipment.Id, ct))
            return "Certificate # already exists in this report.";

        return null;
    }

    // Ocean Import: each number may repeat, but not both together. A blank shipment # or certificate # never counts.
    private async Task<string?> OceanImportNumbersErrorAsync(
        CustomsShipment shipment,
        string? shipmentNumber,
        string? certificateNumber,
        UpdateCustomsShipmentCommand cmd,
        CancellationToken ct)
    {
        var otherCertificates =
            cmd.OceanImportDetails?.Houses?.Select(h => Clean(h.CertificateNumber)) ??
            shipment.Houses.Where(h => !h.IsFirst).Select(h => h.CertificateNumber);

        var certificates = otherCertificates.Prepend(certificateNumber).OfType<string>().ToList();

        if (shipmentNumber is null || certificates.Count == 0)
            return null;

        var repeated =
            certificates
                .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1)?.Key ??
            await customsShipmentRepository.FindCertificateWithShipmentNumberAsync(
                shipmentNumber, certificates, shipment.Id, ct);

        return repeated is null
            ? null
            : $"Shipment # {shipmentNumber} with certificate # {repeated} already exists in Ocean import.";
    }

    private static void ApplyHouses(
        CustomsShipment shipment,
        IReadOnlyList<UpdateOceanImportHouse> houses)
    {
        foreach (var h in houses)
        {
            var house = shipment.Houses.Single(x => x.Id == h.Id);

            house.CertificateNumber = Clean(h.CertificateNumber);
            house.Track = Clean(h.Track);
            house.CustomsDeclarations = Clean(h.CustomsDeclarations);
            house.Hbl = Clean(h.Hbl);
            house.Commodity = Clean(h.Commodity);
            house.MissingDocs = Clean(h.MissingDocs);
            house.InspectionDate = h.InspectionDate;
            house.CurrentStage = Clean(h.CurrentStage);
        }
    }

    // Shipment type rules: Direct has no HB/L; Consolidation sends all its other houses.
    private static Result CheckShipmentType(
        CustomsShipment shipment,
        UpdateOceanImportDetails d)
    {
        var shipmentType = shipment.OceanImportDetails!.ShipmentType;

        if (shipmentType == OceanImportShipmentType.Direct && Clean(d.Hbl) is not null)
            return Result.Failure("Direct shipments have no HB/L.");

        if (shipmentType != OceanImportShipmentType.Consolidation)
            return d.Houses is { Count: > 0 }
                ? Result.Failure("Only Consolidation shipments have several houses.")
                : Result.Success();

        var otherIds = shipment.Houses.Where(h => !h.IsFirst).Select(h => h.Id).Order();

        return d.Houses is null || d.Houses.Select(h => h.Id).Order().SequenceEqual(otherIds)
            ? Result.Success()
            : Result.Failure("The houses do not match this shipment. Refresh and try again.");
    }

    private async Task<Result> UpdateOceanImportAsync(
        CustomsShipment shipment,
        UpdateCustomsShipmentCommand cmd,
        CancellationToken ct)
    {
        if (cmd.OceanExportDetails is not null || cmd.DomesticImportDetails is not null)
            return Result.Failure("Details do not match the shipment report type.");

        var d = cmd.OceanImportDetails;
        if (d is null)
            return Result.Success();

        var details = shipment.OceanImportDetails!;

        var typeResult = CheckShipmentType(shipment, d);
        if (typeResult.IsFailure)
            return typeResult;

        var hbl = Clean(d.Hbl);
        var hbls = (d.Houses ?? []).Select(h => Clean(h.Hbl)).Prepend(hbl).OfType<string>().ToList();

        if (hbls.Distinct(StringComparer.OrdinalIgnoreCase).Count() != hbls.Count)
            return Result.Failure("Every house needs its own HB/L.");

        if (hbls.Count > 0 &&
            await customsShipmentRepository.FindExistingHblAsync(hbls, shipment.Id, ct) is { } existingHbl)
            return Result.Failure(hbls.Count > 1
                ? $"HB/L {existingHbl} already exists in Ocean import."
                : "HB/L already exists in Ocean import.");

        var containersResult = ApplyContainers(
            shipment,
            currentCount: details.NumberOfContainers,
            newCount: d.NumberOfContainers,
            d.ContainerType,
            d.Containers,
            out var containerType);

        if (containersResult.IsFailure)
            return containersResult;

        details.NumberOfContainers = d.NumberOfContainers;
        details.ContainerType = containerType;
        details.ShippingLine = Clean(d.ShippingLine);
        details.Pod = Clean(d.Pod);
        details.Terminal = Clean(d.Terminal);
        details.EtaDate = d.EtaDate; // Create-form field that stays editable
        if (d.ClearanceType is { } clearanceType)
            details.ClearanceType = clearanceType; // Create-form field that stays editable (null keeps it)
        details.AtaDate = d.AtaDate;
        details.FreeTime = d.FreeTime;
        details.DateOfFreeTimeEnd = d.DateOfFreeTimeEnd;
        details.DoDate = d.DoDate;
        details.StorageFreeTime = d.StorageFreeTime;

        // The flat fields of the request belong to the first house; "houses" carries the others.
        var firstHouse = shipment.Houses.Single(x => x.IsFirst);
        firstHouse.Hbl = hbl;
        firstHouse.CustomsDeclarations = Clean(d.CustomsDeclarations);
        firstHouse.Commodity = Clean(d.Commodity);
        firstHouse.MissingDocs = Clean(d.MissingDocs);
        firstHouse.Track = Clean(d.Track);
        // Inspection date exists only for Red / GreenImports; any other track (or none) clears it.
        firstHouse.InspectionDate = OceanImportTrack.AllowsInspection(firstHouse.Track) ? d.InspectionDate : null;
        firstHouse.CurrentStage = Clean(d.CurrentStage);

        if (d.Houses is not null)
            ApplyHouses(shipment, d.Houses);

        // The first house to reach the stage suggests the whole shipment.
        // FCL Customs Suggestions trigger: None -> Pending only (Pending / Approved / Dismissed never re-trigger).
        if (details.FclSuggestionStatus == FclSuggestionStatus.None &&
            shipment.Houses.Any(x => OceanImportStage.SuggestsFcl(x.CurrentStage)))
        {
            details.FclSuggestionStatus = FclSuggestionStatus.Pending;
            details.FclSuggestedAtUtc = clock.GetUtcNow().UtcDateTime;
        }

        return Result.Success();
    }

    private static Result UpdateOceanExport(
        CustomsShipment shipment,
        UpdateCustomsShipmentCommand cmd)
    {
        if (cmd.OceanImportDetails is not null || cmd.DomesticImportDetails is not null)
            return Result.Failure("Details do not match the shipment report type.");

        var d = cmd.OceanExportDetails;
        if (d is null)
            return Result.Success();

        var details = shipment.OceanExportDetails!;

        var customsArea = Clean(d.CustomsArea);
        if (details.CertificationType == OceanExportCertificationType.Certificate && customsArea is not null)
            return Result.Failure("Customs area must be blank for Certificate.");

        // NumberOfContainers is a locked create-form field for Ocean export.
        var containersResult = ApplyContainers(
            shipment,
            currentCount: details.NumberOfContainers,
            newCount: details.NumberOfContainers,
            d.ContainerType,
            d.Containers,
            out var containerType);

        if (containersResult.IsFailure)
            return containersResult;

        details.CustomsArea = customsArea;
        details.ContainerType = containerType;
        details.Cutoff = d.Cutoff;
        details.LoadingDate = d.LoadingDate;
        details.CertificateDate = d.CertificateDate;
        details.DateOfCoo = d.DateOfCoo;
        details.DateOfReceivingForm13 = d.DateOfReceivingForm13;

        return Result.Success();
    }

    private static Result UpdateDomesticImport(
        CustomsShipment shipment,
        UpdateCustomsShipmentCommand cmd)
    {
        if (cmd.OceanImportDetails is not null || cmd.OceanExportDetails is not null)
            return Result.Failure("Details do not match the shipment report type.");

        var d = cmd.DomesticImportDetails;
        if (d is null)
            return Result.Success();

        var details = shipment.DomesticImportDetails!;

        details.MissingDocs = Clean(d.MissingDocs);
        details.DateOfReceivingMissingDocs = d.DateOfReceivingMissingDocs;

        return Result.Success();
    }

    // Merged: one shared ContainerType, no CustomsContainers rows.
    // Split: one CustomsContainers row per container, ContainerType null.
    private static Result ApplyContainers(
        CustomsShipment shipment,
        int? currentCount,
        int? newCount,
        string? containerType,
        IReadOnlyList<string>? containers,
        out string? mergedContainerType)
    {
        mergedContainerType = null;

        var isSplit = shipment.Containers.Count > 0;
        var wantsSplit = containers is { Count: > 0 };

        if (isSplit && newCount != currentCount)
            return Result.Failure("Merge the containers before changing the number of containers.");

        if (!wantsSplit)
        {
            mergedContainerType = Clean(containerType);
            shipment.Containers.Clear();
            return Result.Success();
        }

        if (newCount != containers!.Count)
            return Result.Failure("One container type is needed for every container.");

        var current = shipment.Containers
            .OrderBy(x => x.Ordinal)
            .Select(x => x.ContainerType);

        if (current.SequenceEqual(containers))
            return Result.Success();

        shipment.Containers.Clear();

        for (var i = 0; i < containers.Count; i++)
        {
            shipment.Containers.Add(new CustomsContainer
            {
                ShipmentId = shipment.Id,
                Ordinal = (short)(i + 1),
                ContainerType = containers[i]
            });
        }

        return Result.Success();
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
