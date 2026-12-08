using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

// Shipment type and houses of one Ocean Import shipment.
// PROTOTYPE: kept in memory only, not mapped in CustomsClearanceDbContext. In the database phase
// ShipmentType becomes a column on OceanImportDetails and OceanImportHouse becomes a table.
public class OceanImportBreakdown
{
    public Guid ShipmentId { get; set; }

    public OceanImportShipmentType ShipmentType { get; set; }

    // Always at least one row: Direct, Back to Back and LCL have exactly one, Consolidation has one per house.
    public List<OceanImportHouse> Houses { get; set; } = new();
}

public class OceanImportHouse
{
    public Guid Id { get; set; }

    public Guid ShipmentId { get; set; }

    public short Ordinal { get; set; }

    public Guid ClientId { get; set; }

    public string? Factory { get; set; } // Only for clients that have factories (CustomsClientFactory)

    public string AcidNumber { get; set; } = null!;

    // Table-editable fields. Empty on the first house: its values are the shipment's own columns.
    public string? CertificateNumber { get; set; }
    public string? Track { get; set; }
    public string? CustomsDeclarations { get; set; }
    public string? Hbl { get; set; }
    public string? Commodity { get; set; }
    public string? MissingDocs { get; set; }
    public DateOnly? InspectionDate { get; set; }
    public string? CurrentStage { get; set; }
    public string? LatestUpdate { get; set; }

    public List<CustomsUpdateLog> UpdateLogs { get; set; } = new(); // Append-only

    public bool IsFirst => Ordinal == 1;
}
