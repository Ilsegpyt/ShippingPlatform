using System.Text.Json.Serialization;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

public class CustomsShipment
{
    public Guid Id { get; set; }

    public ReportType ReportType { get; set; }

    public string? ShipmentNumber { get; set; }

    public Guid ClientId { get; set; }

    public string? CertificateNumber { get; set; }

    public CustomsShipmentStatus Status { get; set; } = CustomsShipmentStatus.Open;

    public string? LatestUpdate { get; set; }

    public DateTime? ClosedAtUtc { get; set; }
    public string? ClosedByUserId { get; set; }
    public string? ClosedByName { get; set; }

    // COST STATUS (closed Ocean Import): Sent first, then Received by a different user.
    public DateTime? CostSentAtUtc { get; set; }
    public string? CostSentByUserId { get; set; }
    public string? CostSentByName { get; set; }
    public DateTime? CostReceivedAtUtc { get; set; }
    public string? CostReceivedByUserId { get; set; }
    public string? CostReceivedByName { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    // Creator: Closed shipments are visible to report executives only when they created them.
    public string? CreatedByUserId { get; set; }
    public string? CreatedByName { get; set; }

    // Soft delete (Inactive archive). Status keeps its value (Open / Closed) from before deactivation.
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedByUserId { get; set; }
    public string? DeletedByName { get; set; }

    // Soft lock (one editor at a time), same rules as FCL operations: a lock expires after the timeout
    // unless the editor renews it (heartbeat), and a save by the holder releases it.
    public Guid? LockedByUserId { get; private set; }
    public string? LockedByName { get; private set; }
    public DateTime? LockedAtUtc { get; private set; }

    public bool IsLockActive(DateTime utcNow, int timeoutMinutes = 10)
    {
        if (!LockedByUserId.HasValue || !LockedAtUtc.HasValue)
            return false;

        return LockedAtUtc.Value.AddMinutes(timeoutMinutes) > utcNow;
    }

    public void AcquireLock(Guid userId, string? userName, DateTime utcNow)
    {
        LockedByUserId = userId;
        LockedByName = string.IsNullOrWhiteSpace(userName) ? "User" : userName.Trim();
        LockedAtUtc = utcNow.Kind == DateTimeKind.Utc ? utcNow : DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
    }

    public void ReleaseLock()
    {
        LockedByUserId = null;
        LockedByName = null;
        LockedAtUtc = null;
    }

    public void MarkAsInactive(string? userId, string? userName, DateTime atUtc)
    {
        if (IsDeleted)
            throw new InvalidOperationException("Customs shipment is already inactive.");

        IsDeleted = true;
        DeletedAtUtc = atUtc;
        DeletedByUserId = userId;
        DeletedByName = string.IsNullOrWhiteSpace(userName) ? "User" : userName.Trim();

        // Keep the details' IsDeleted in step: their filtered unique indexes (Mbl, Hbl, AcidNumber,
        // BookingNumber, CommercialInvoiceNumber) must not block reuse by a new shipment.
        if (OceanImportDetails is not null) OceanImportDetails.IsDeleted = true;
        if (OceanExportDetails is not null) OceanExportDetails.IsDeleted = true;
        if (DomesticImportDetails is not null) DomesticImportDetails.IsDeleted = true;
        foreach (var house in Houses) house.IsDeleted = true;
    }

    public OceanImportDetails? OceanImportDetails { get; set; }
    public OceanExportDetails? OceanExportDetails { get; set; }
    public DomesticImportDetails? DomesticImportDetails { get; set; }

    public List<CustomsContainer> Containers { get; set; } = new();

    // Ocean Import only. Not serialized: the API adds the houses in their own shape (OceanImportBreakdownJson).
    [JsonIgnore]
    public List<OceanImportHouse> Houses { get; set; } = new();

    // Keeps the older single-house columns equal to the first house until nothing reads them any more.
    public void CopyFirstHouseToShipment()
    {
        var house = Houses.Single(x => x.IsFirst);
        var details = OceanImportDetails!;

        ClientId = house.ClientId;
        CertificateNumber = house.CertificateNumber;
        LatestUpdate = house.LatestUpdate;
        details.AcidNumber = house.AcidNumber;
        details.Track = house.Track;
        details.CustomsDeclarations = house.CustomsDeclarations;
        details.Hbl = house.Hbl;
        details.Commodity = house.Commodity;
        details.MissingDocs = house.MissingDocs;
        details.InspectionDate = house.InspectionDate;
        details.CurrentStage = house.CurrentStage;
    }
    public List<CustomsUpdateLog> UpdateLogs { get; set; } = new();
}
