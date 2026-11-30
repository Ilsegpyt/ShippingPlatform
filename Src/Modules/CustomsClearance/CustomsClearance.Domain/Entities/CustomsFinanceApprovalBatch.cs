using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Domain.Entities;

// Immutable record of one batch approval (Approved Requests -> History). Holds a snapshot of every
// shipment and its amounts, so History stays accurate after shipments close or change.
public class CustomsFinanceApprovalBatch
{
    public Guid Id { get; set; }

    public string ReferenceNumber { get; set; } = null!; // ARR-yyyyMMdd-NNN / REL-yyyyMMdd-NNN (Cairo date)

    public CustomsFinanceKind Kind { get; set; }

    public DateTime ApprovedAtUtc { get; set; }
    public string? ApprovedByUserId { get; set; }
    public string ApprovedByName { get; set; } = null!;

    public string? Note { get; set; }

    public int ShipmentCount { get; set; }

    public decimal? TotalEgp { get; set; }
    public decimal? TotalEur { get; set; }
    public decimal? TotalUsd { get; set; }

    public string? ExtraTotalsJson { get; set; } // { "GBP": 500.00, ... }

    public ICollection<CustomsFinanceApprovalBatchItem> Items { get; set; } = new List<CustomsFinanceApprovalBatchItem>();
}

public class CustomsFinanceApprovalBatchItem
{
    public Guid Id { get; set; }

    public Guid BatchId { get; set; }

    public Guid ShipmentId { get; set; }
    public string? ShipmentNumber { get; set; }
    public Guid ClientId { get; set; }
    public string Mbl { get; set; } = null!;
    public string? ShippingLine { get; set; }
    public string? ItemName { get; set; }

    public DateOnly? ReferenceDate { get; set; } // ETA for Arrival, ATA for Release

    public decimal? Egp { get; set; }
    public decimal? Eur { get; set; }
    public decimal? Usd { get; set; }

    public string? ExtraAmountsJson { get; set; } // { "GBP": 500.00, ... }
}
