namespace CustomsClearance.Domain.Entities;

// One extra currency amount (besides EGP / EUR / USD) of a finance request item, e.g. GBP, AED, SAR.
// Unique per item; different items of the same request may use the same currency.
public class CustomsFinanceExtraAmount
{
    public Guid Id { get; set; }

    public Guid FinanceRequestItemId { get; set; }

    public string CurrencyCode { get; set; } = null!; // uppercase, trimmed

    public decimal Amount { get; set; }
}
