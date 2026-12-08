namespace CustomsClearance.Domain.Entities;

// Extra data of one Ocean Import shipment, entered by a second employee on the Supplementary Data page.
// Linked by ShipmentId / HouseId only; the main shipment data is never copied here.
// The tables exist, but the application still uses InMemoryOceanImportSupplementaryRepository until the EF one replaces it.
public class OceanImportSupplementary
{
    public Guid ShipmentId { get; set; }

    public string? Incoterms { get; set; }
    public string? Pol { get; set; }
    public DateOnly? CustomsStartDate { get; set; }
    public DateOnly? CustomsReleasedDate { get; set; }
    public DateOnly? DeliverToFactoryDate { get; set; }
    public DateOnly? DthcPaidDate { get; set; }

    public List<OceanImportHouseSupplementary> Houses { get; set; } = new();

    // Raised by every save, so a save based on older data is refused. 0 = never saved.
    public int Version { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public int? TotalCustomsDays =>
        CustomsReleasedDate is { } released && CustomsStartDate is { } start
            ? released.DayNumber - start.DayNumber
            : null;
}

public class OceanImportHouseSupplementary
{
    public Guid HouseId { get; set; }

    public string? Shipper { get; set; }
    public string? Invoice { get; set; }
    public decimal? CiValueUsd { get; set; }
    public string? ReceivedDocs { get; set; } // BL / PL / CI
    public DateOnly? ReceivedForm4Date { get; set; }
    public string? UnreceivedDocs { get; set; }
}

// "Received DOCS daily updates" of one house. Append-only.
public class OceanImportDocsUpdate
{
    public Guid Id { get; set; }

    public Guid ShipmentId { get; set; }

    public Guid HouseId { get; set; }

    public string UpdateText { get; set; } = null!;

    public DateTime UpdatedAtUtc { get; set; }

    public string UpdatedBy { get; set; } = null!;
}
