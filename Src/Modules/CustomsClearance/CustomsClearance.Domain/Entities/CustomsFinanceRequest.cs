using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

// Customs Finance state of one shipment (1:1, created on the first Approve / Exclude).
// Egp / Eur / Usd default to null until populated from accounting (and remain editable per request).
public class CustomsFinanceRequest
{
    public Guid ShipmentId { get; set; }

    public CustomsFinanceStatus Status { get; set; }

    public DateOnly? DeferredUntilDate { get; set; } // Cairo date; Deferred only

    public string? Note { get; set; }

    public decimal? Egp { get; set; }
    public decimal? Eur { get; set; }
    public decimal? Usd { get; set; }

    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedByName { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
    public string UpdatedByName { get; set; } = null!;
}
