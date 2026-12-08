using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

public class OceanImportDetails
{
    public Guid ShipmentId { get; set; }

    // Mirrors CustomsShipment.IsDeleted so the filtered unique indexes ignore Inactive shipments.
    public bool IsDeleted { get; set; }

    public OceanImportShipmentType? ShipmentType { get; set; } // Null only on shipments created before types existed

    public CustomsClearanceType ClearanceType { get; set; }

    public string? AcidNumber { get; set; }
    public string Mbl { get; set; } = null!;
    public string? Hbl { get; set; }

    public string? CustomsDeclarations { get; set; }

    public int? NumberOfContainers { get; set; } // Entered in the table, not the create form
    public string? ContainerType { get; set; } // Merged type; null when split

    public string? ShippingLine { get; set; }
    public string? Commodity { get; set; }
    public string? Pod { get; set; }
    public string? Terminal { get; set; }

    public DateOnly EtaDate { get; set; }
    public DateOnly? AtaDate { get; set; }

    public int? FreeTime { get; set; }
    public DateOnly? DateOfFreeTimeEnd { get; set; }

    public DateOnly? DoDate { get; set; }

    public string? MissingDocs { get; set; }

    public string? Track { get; set; } // OceanImportTrack value; set from the table only

    public DateOnly? InspectionDate { get; set; }

    public string? CurrentStage { get; set; }
    public int? StorageFreeTime { get; set; } // Days

    // FCL Customs Suggestions: Pending once the inspection-report stage is reached, then decided from the FCL tab.
    public FclSuggestionStatus FclSuggestionStatus { get; set; } = FclSuggestionStatus.None;
    public DateTime? FclSuggestedAtUtc { get; set; }
    public DateTime? FclDecidedAtUtc { get; set; }
    public string? FclDecidedByName { get; set; }
    public Guid? FclOperationId { get; set; }
}
