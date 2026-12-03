namespace CustomsClearance.Domain.Entities;

// One priced item of a finance request: Arrival has a single "DTHC" item; Release has one or more
// expense items, each with its own EGP / EUR / USD and extra currencies. Unique on (FinanceRequestId, Ordinal).
public class CustomsFinanceRequestItem
{
    public Guid Id { get; set; }

    public Guid FinanceRequestId { get; set; }

    public int Ordinal { get; set; } // 1-based display order

    // "DTHC" for Arrival; the chosen expense type (or a custom description) for Release.
    public string ItemName { get; set; } = null!;

    public decimal? Egp { get; set; }
    public decimal? Eur { get; set; }
    public decimal? Usd { get; set; }

    public ICollection<CustomsFinanceExtraAmount> ExtraAmounts { get; set; } = new List<CustomsFinanceExtraAmount>();
}
