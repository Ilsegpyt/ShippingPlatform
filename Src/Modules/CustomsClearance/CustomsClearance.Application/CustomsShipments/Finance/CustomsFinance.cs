using System.Text.Json;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.CustomsShipments.Finance;

// Customs Finance screen: Open Ocean Import shipments, all day comparisons in Cairo time. After a shipment closes, a
// request that reached Approved Requests stays until it goes to History (see CustomsFinanceRepository.ActiveRows).
// Arrival is one request per shipment. Release is one request per house: each house joins, is approved, deferred and
// leaves into History on its own. A finance "id" is therefore the shipment id for Arrival and the house id for Release.
//
// Arrival (DTHC):
//   Forecast : Today <= EtaDate <= Today + 15, excluding Disbursed (confirmed into History)
//   Request  : (no decision and ArrivalOverdueFrom <= EtaDate <= Today + 1, or EtaDate = Today + 1) or Pending (restored) or Deferred with DeferredUntilDate <= Today
//   Approved : Approved
//   Excluded : Deferred with DeferredUntilDate > Today
// Release:
//   Forecast : AtaDate <= Today <= AtaDate + 15 and (CurrentStage is one of CustomsReleaseStage.Qualifying,
//              or Blue / Green track from ATA + 1, or Yellow track from ATA + 2 = 48h), excluding Disbursed
//   Request  : (no decision and CurrentStage in CustomsReleaseStage.Request: PricingCompleted / AwaitingClientConfirmation / DutiesPaid) or Pending or Deferred with DeferredUntilDate <= Today
//   Approved / Excluded : as Arrival
// Disbursed requests have left Approved Requests into an approval batch (History).
public enum CustomsFinanceTab
{
    Forecast = 1,
    Request = 2,
    Approved = 3,
    Excluded = 4
}

// Defer is the only exclude mode (OnHold = 2 was removed; do not reuse).
public enum CustomsFinanceExcludeMode
{
    Defer = 1
}

public static class CustomsFinanceWindow
{
    public const int ForecastDays = 15;

    // Arrival requests without a decision stay on the request list after their day, starting with this ETA
    // (the go-live date of the rule, so older open shipments do not all show up at once).
    public static readonly DateOnly ArrivalOverdueFrom = new(2026, 12, 7);
}

public static class CustomsFinanceItem
{
    public const string Arrival = "DTHC";
    public const string Other = "Other";

    public const int MaxItems = 50;
    public const int MaxExtraCurrencies = 20;
}

// One priced item of a request: its own EGP / EUR / USD and extra currencies.
public sealed record CustomsFinanceItemDto(
    Guid Id,
    int Ordinal,
    string? ItemName,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyDictionary<string, decimal> ExtraAmounts);

// Shipment-level Egp / Eur / Usd / ExtraAmounts are the sums across Items (empty Items when no request yet).
// Release: Id is the house id, and the client, certificate and stage are that house's.
// Arrival: Id is the shipment id, ClientIds cover every house, and the certificate and stage are the first house's.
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
    CustomsFinanceStatus? FinanceStatus,
    DateOnly? DeferredUntilDate,
    string? Note,
    DateTime? ApprovedAtUtc,
    string? ApprovedByName,
    DateTime? ReturnedAtUtc,
    string? ReturnedByName,
    DateTime? UpdatedAtUtc,
    string? UpdatedByName,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyDictionary<string, decimal> ExtraAmounts,
    IReadOnlyList<CustomsFinanceItemDto> Items,
    IReadOnlyList<Guid> ClientIds,
    Guid ShipmentId,
    short? HouseOrdinal,
    int HouseCount);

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

// Returned*: rows of that list that were excluded from Approved Requests (alert badges).
public sealed record CustomsFinanceCounts(
    DateOnly Today,
    CustomsFinanceKind Kind,
    int Forecast,
    int Request,
    int Approved,
    int Excluded,
    int History,
    int ReturnedRequest,
    int ReturnedExcluded);

public sealed record CustomsFinanceExtraAmountInput(string CurrencyCode, decimal Amount);

// One priced item as sent by the amounts editor; blank amounts are null.
public sealed record CustomsFinanceItemInput(
    string? ItemName,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyList<CustomsFinanceExtraAmountInput>? ExtraAmounts);

// ---------- History (approval batches) ----------
// Egp / Eur / Usd / ExtraAmounts are the shipment totals; Items is the per-item snapshot.
public sealed record CustomsFinanceBatchItemDto(
    Guid Id,
    Guid ShipmentId,
    string? ShipmentNumber,
    Guid ClientId,
    string Mbl,
    string? ShippingLine,
    DateOnly? ReferenceDate,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    IReadOnlyDictionary<string, decimal> ExtraAmounts,
    IReadOnlyList<CustomsFinanceItemDto> Items,
    IReadOnlyList<Guid> ClientIds,
    Guid? HouseId,
    short? HouseOrdinal,
    int HouseCount);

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

// What a finance id points to: a shipment (Arrival) or one of its houses (Release), with the data a batch keeps.
public sealed record CustomsFinanceTarget(
    Guid Id,
    Guid ShipmentId,
    Guid? HouseId,
    string? ShipmentNumber,
    Guid ClientId,
    string Mbl,
    string? ShippingLine,
    DateOnly EtaDate,
    DateOnly? AtaDate,
    bool IsClosed);

public sealed record CustomsFinanceHouse(Guid Id, Guid ShipmentId, short Ordinal, Guid ClientId);

// Approval batch entity -> DTO (batch approve result and History).
public static class CustomsFinanceBatchMapping
{
    // An Arrival item keeps the first client only; the others come from the houses, whose clients never change.
    public static CustomsFinanceBatchDto ToDto(
        CustomsFinanceApprovalBatch b,
        ILookup<Guid, CustomsFinanceHouse> houses) =>
        new(
            b.Id,
            b.ReferenceNumber,
            b.Kind,
            b.ApprovedAtUtc,
            b.ApprovedByUserId,
            b.ApprovedByName,
            b.Note,
            b.ShipmentCount,
            b.TotalEgp,
            b.TotalEur,
            b.TotalUsd,
            CustomsFinanceAmountsJson.Read(b.ExtraTotalsJson),
            b.Items
                .OrderBy(i => i.ShipmentNumber)
                .ThenBy(i => i.Mbl)
                .ThenBy(i => Ordinal(i, houses))
                .Select(i => new CustomsFinanceBatchItemDto(
                    i.Id,
                    i.ShipmentId,
                    i.ShipmentNumber,
                    i.ClientId,
                    i.Mbl,
                    i.ShippingLine,
                    i.ReferenceDate,
                    i.Egp,
                    i.Eur,
                    i.Usd,
                    CustomsFinanceAmountsJson.Read(i.ExtraAmountsJson),
                    i.Lines
                        .OrderBy(l => l.Ordinal)
                        .Select(l => new CustomsFinanceItemDto(
                            l.Id,
                            l.Ordinal,
                            l.ItemName,
                            l.Egp,
                            l.Eur,
                            l.Usd,
                            CustomsFinanceAmountsJson.Read(l.ExtraAmountsJson)))
                        .ToList(),
                    i.HouseId is null && houses.Contains(i.ShipmentId) ? ClientIds(houses[i.ShipmentId]) : [i.ClientId],
                    i.HouseId,
                    Ordinal(i, houses),
                    houses[i.ShipmentId].Count()))
                .ToList());

    public static IReadOnlyList<Guid> ClientIds(IEnumerable<CustomsFinanceHouse> houses) =>
        houses.Select(h => h.ClientId).Distinct().ToList();

    private static short? Ordinal(CustomsFinanceApprovalBatchItem item, ILookup<Guid, CustomsFinanceHouse> houses) =>
        item.HouseId is null ? null : houses[item.ShipmentId].FirstOrDefault(h => h.Id == item.HouseId)?.Ordinal;
}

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
