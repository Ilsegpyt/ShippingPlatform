using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

// Customs Finance state: one Arrival request per shipment and one Release request per house, independent of each
// other (unique on ShipmentId + Kind + HouseId). Created on the first amounts save / Approve / Exclude.
// The priced lines live in Items (Arrival: one "DTHC" item; Release: one or more expense items).
// Shipment amounts are never stored here: they are summed from Items and their ExtraAmounts.
public class CustomsFinanceRequest
{
    public Guid Id { get; set; }

    public Guid ShipmentId { get; set; }

    public Guid? HouseId { get; set; } // Release only; null for Arrival

    public CustomsFinanceKind Kind { get; set; }

    public CustomsFinanceStatus Status { get; set; }

    public DateOnly? DeferredUntilDate { get; set; } // Cairo date; Deferred only

    public string? Note { get; set; }

    public ICollection<CustomsFinanceRequestItem> Items { get; set; } = new List<CustomsFinanceRequestItem>();

    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedByName { get; set; }

    // Set when the request was excluded from Approved Requests (Screen 3), so the Finance Request owner is alerted.
    // Kept through Restore / amounts edits; cleared by the next Approve or an exclude from Finance Request. Note = the reason.
    public DateTime? ReturnedAtUtc { get; set; }
    public string? ReturnedByName { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
    public string UpdatedByName { get; set; } = null!;
}
