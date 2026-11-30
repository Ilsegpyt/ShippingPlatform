namespace CustomsClearance.Domain.Entities;

// One extra currency amount (besides EGP / EUR / USD) of a finance request, e.g. GBP, AED, SAR.
public class CustomsFinanceExtraAmount
{
    public Guid Id { get; set; }

    public Guid FinanceRequestId { get; set; }

    public string CurrencyCode { get; set; } = null!; // uppercase, trimmed

    public decimal Amount { get; set; }
}
