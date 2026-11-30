using System.Text.Json;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.CustomsShipments.Finance;

// Customs Finance screen: Open Ocean Import shipments only, all day comparisons in Cairo time.
// Each shipment has up to two independent finance requests: Arrival and Release (unique on ShipmentId + Kind).
//
// Arrival (DTHC):
//   Forecast : Today <= EtaDate <= Today + 15
//   Request  : (no decision and EtaDate = Today + 1) or Pending (restored) or Deferred with DeferredUntilDate <= Today
//   Approved : Approved
//   Excluded : OnHold, or Deferred with DeferredUntilDate > Today
// Release:
//   Forecast : AtaDate <= Today <= AtaDate + 15 and CurrentStage is one of CustomsReleaseStage.Qualifying
//   Request  : (no decision and CurrentStage = PricingCompleted) or Pending or Deferred with DeferredUntilDate <= Today
//   Approved / Excluded : as Arrival
// Disbursed requests have left Approved Requests into an approval batch (History).
public enum CustomsFinanceTab
{
    Forecast = 1,
    Request = 2,
    Approved = 3,
    Excluded = 4
}

public enum CustomsFinanceExcludeMode
{
    Defer = 1,
    OnHold = 2
}

public static class CustomsFinanceWindow
{
    public const int ForecastDays = 15;
}

public static class CustomsFinanceItem
{
    public const string Arrival = "DTHC";
    public const string Other = "Other";
}

public sealed record CustomsFinanceRow(
    Guid Id,
    string? ShipmentNumber,
    Guid ClientId,
    string? CertificateNumber,
    string Mbl,
    string? ShippingLine,
    DateOnly EtaDate,
    DateOnly? AtaDate,
    string? CurrentStage,
    CustomsFinanceKind Kind,
    string? ItemName,
    CustomsFinanceStatus? FinanceStatus,
    DateOnly? DeferredUntilDate,
    string? Note,
    DateTime? ApprovedAtUtc,
    string? ApprovedByName,
    DateTime? UpdatedAtUtc,
    string? UpdatedByName,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyDictionary<string, decimal> ExtraAmounts);

// Sums of the tab's amounts (null while no amounts exist); ExtraTotals per extra currency code.
public sealed record CustomsFinanceTotals(
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyDictionary<string, decimal> ExtraTotals)
{
    public static CustomsFinanceTotals Empty { get; } =
        new(null, null, null, new Dictionary<string, decimal>());
}

public sealed record CustomsFinanceList(
    IReadOnlyList<CustomsFinanceRow> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    DateOnly Today,
    CustomsFinanceKind Kind,
    CustomsFinanceTotals Totals,
    IReadOnlyList<string> ActiveExtraCurrencies);

public sealed record CustomsFinanceCounts(
    DateOnly Today,
    CustomsFinanceKind Kind,
    int Forecast,
    int Request,
    int Approved,
    int Excluded,
    int History);

public sealed record CustomsFinanceExtraAmountInput(string CurrencyCode, decimal Amount);

// ---------- History (approval batches) ----------
public sealed record CustomsFinanceBatchItemDto(
    Guid Id,
    Guid ShipmentId,
    string? ShipmentNumber,
    Guid ClientId,
    string Mbl,
    string? ShippingLine,
    string? ItemName,
    DateOnly? ReferenceDate,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyDictionary<string, decimal> ExtraAmounts);

public sealed record CustomsFinanceBatchDto(
    Guid Id,
    string ReferenceNumber,
    CustomsFinanceKind Kind,
    DateTime ApprovedAtUtc,
    string? ApprovedByUserId,
    string ApprovedByName,
    string? Note,
    int ShipmentCount,
    decimal? TotalEgp,
    decimal? TotalEur,
    decimal? TotalUsd,
    IReadOnlyDictionary<string, decimal> ExtraTotals,
    IReadOnlyList<CustomsFinanceBatchItemDto> Items);

public sealed record CustomsFinanceHistoryList(
    IReadOnlyList<CustomsFinanceBatchDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    CustomsFinanceKind Kind,
    IReadOnlyList<string> ActiveExtraCurrencies);

// Snapshot of an approved request taken when a batch is approved.
public sealed record CustomsFinanceBatchShipment(
    Guid ShipmentId,
    string? ShipmentNumber,
    Guid ClientId,
    string Mbl,
    string? ShippingLine,
    DateOnly EtaDate,
    DateOnly? AtaDate);

// JSON form of extra currency dictionaries stored on batches / batch items.
public static class CustomsFinanceAmountsJson
{
    private static readonly IReadOnlyDictionary<string, decimal> None = new Dictionary<string, decimal>();

    public static string? Write(IReadOnlyDictionary<string, decimal> amounts) =>
        amounts.Count == 0 ? null : JsonSerializer.Serialize(amounts.OrderBy(x => x.Key, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => x.Value));

    public static IReadOnlyDictionary<string, decimal> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return None;

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, decimal>>(json) ?? (IReadOnlyDictionary<string, decimal>)None;
        }
        catch (JsonException)
        {
            return None;
        }
    }
}
