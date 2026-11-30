using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

// Customs Finance state of one shipment per kind (Arrival / Release): unique on (ShipmentId, Kind),
// created on the first amounts save / Approve / Exclude.
// Egp / Eur / Usd are kept as columns for fast SQL totals; any other currency lives in ExtraAmounts.
public class CustomsFinanceRequest
{
    public Guid Id { get; set; }

    public Guid ShipmentId { get; set; }

    public CustomsFinanceKind Kind { get; set; }

    public CustomsFinanceStatus Status { get; set; }

    public DateOnly? DeferredUntilDate { get; set; } // Cairo date; Deferred only

    public string? Note { get; set; }

    // Arrival is always "DTHC"; Release holds the chosen expense type (or a custom description).
    public string? ItemName { get; set; }

    public decimal? Egp { get; set; }
    public decimal? Eur { get; set; }
    public decimal? Usd { get; set; }

    public ICollection<CustomsFinanceExtraAmount> ExtraAmounts { get; set; } = new List<CustomsFinanceExtraAmount>();

    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedByName { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
    public string UpdatedByName { get; set; } = null!;
}
