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
    public Guid? HouseId { get; set; } // Release only; null for Arrival
    public string? ShipmentNumber { get; set; }
    public Guid ClientId { get; set; } // The house's client for Release, the first house's for Arrival
    public string Mbl { get; set; } = null!;
    public string? ShippingLine { get; set; }

    public DateOnly? ReferenceDate { get; set; } // ETA for Arrival, ATA for Release

    // Shipment totals (sum of the lines).
    public decimal? Egp { get; set; }
    public decimal? Eur { get; set; }
    public decimal? Usd { get; set; }

    public string? ExtraAmountsJson { get; set; } // { "GBP": 500.00, ... }

    // Snapshot of the request's priced items (Arrival: one "DTHC" line).
    public ICollection<CustomsFinanceApprovalBatchItemLine> Lines { get; set; } = new List<CustomsFinanceApprovalBatchItemLine>();
}

// One priced item of a shipment inside an approval batch (immutable snapshot).
public class CustomsFinanceApprovalBatchItemLine
{
    public Guid Id { get; set; }

    public Guid BatchItemId { get; set; }

    public int Ordinal { get; set; }

    public string? ItemName { get; set; }

    public decimal? Egp { get; set; }
    public decimal? Eur { get; set; }
    public decimal? Usd { get; set; }

    public string? ExtraAmountsJson { get; set; } // { "GBP": 500.00, ... }
}
