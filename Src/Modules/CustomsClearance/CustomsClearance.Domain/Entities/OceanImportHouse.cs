namespace CustomsClearance.Domain.Entities;

// One house of an Ocean Import shipment. Every shipment has at least one: Direct, Back to Back, LCL and shipments
// created before types existed have exactly one, Consolidation has one per house.
// The first house is also written to the older columns (CustomsShipment / OceanImportDetails) that sorting, the
// dashboard, the archives and the exports still read: see CustomsShipment.CopyFirstHouseToShipment.
public class OceanImportHouse
{
    public Guid Id { get; set; }

    public Guid ShipmentId { get; set; }

    // Mirrors CustomsShipment.IsDeleted so the filtered unique indexes ignore Inactive shipments.
    public bool IsDeleted { get; set; }

    public short Ordinal { get; set; }

    public Guid ClientId { get; set; }

    public Guid? FactoryId { get; set; } // Only for clients that have factories
    public CustomsClientFactory? Factory { get; set; }

    public string? AcidNumber { get; set; } // Required on create; some older shipments have none

    // Table-editable fields.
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
