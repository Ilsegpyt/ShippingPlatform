using CustomsClearance.Application.CustomsShipments.Finance;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.Abstractions.Repositories;

// "id" is the shipment id for Arrival and the house id for Release.
public interface ICustomsFinanceRepository
{
    void Add(CustomsFinanceRequest request);

    void AddItem(CustomsFinanceRequestItem item);

    void RemoveItem(CustomsFinanceRequestItem item);

    void AddExtraAmount(CustomsFinanceExtraAmount amount);

    void RemoveExtraAmount(CustomsFinanceExtraAmount amount);

    void AddBatch(CustomsFinanceApprovalBatch batch);

    // Tracked, with Items and their ExtraAmounts.
    Task<CustomsFinanceRequest?> GetForUpdateAsync(Guid id, CustomsFinanceKind kind, CancellationToken ct = default);

    // Tracked, with Items and their ExtraAmounts.
    Task<IReadOnlyList<CustomsFinanceRequest>> GetManyForUpdateAsync(
        IReadOnlyCollection<Guid> ids,
        CustomsFinanceKind kind,
        CancellationToken ct = default);

    // Open Ocean Import shipments / houses, plus Closed ones whose approved request is not in History yet (inactive ones are hidden).
    Task<IReadOnlyList<CustomsFinanceTarget>> GetOpenTargetsAsync(
        IReadOnlyCollection<Guid> ids,
        CustomsFinanceKind kind,
        CancellationToken ct = default);

    Task<CustomsFinanceTarget?> GetOpenTargetAsync(Guid id, CustomsFinanceKind kind, CancellationToken ct = default);

    // Houses by shipment id, first house first (inactive shipments included).
    Task<ILookup<Guid, CustomsFinanceHouse>> GetHousesAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default);

    Task<(IReadOnlyList<CustomsFinanceRow> Items, int TotalCount, CustomsFinanceTotals Totals)> GetPagedAsync(
        CustomsFinanceKind kind,
        CustomsFinanceTab tab,
        DateOnly today,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<int> CountAsync(CustomsFinanceKind kind, CustomsFinanceTab tab, DateOnly today, CancellationToken ct = default);

    // Rows of the tab that were excluded from Approved Requests and not approved or re-deferred since.
    Task<int> CountReturnedAsync(CustomsFinanceKind kind, CustomsFinanceTab tab, DateOnly today, CancellationToken ct = default);

    // Reference numbers already used with this prefix (e.g. "ARR-20261130-").
    Task<IReadOnlyList<string>> GetBatchReferencesAsync(string prefix, CancellationToken ct = default);

    Task<(IReadOnlyList<CustomsFinanceApprovalBatch> Items, int TotalCount)> GetHistoryPagedAsync(
        CustomsFinanceKind kind,
        string? search,
        DateTime? approvedFromUtc,
        DateTime? approvedToUtcExclusive,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<int> CountHistoryAsync(CustomsFinanceKind kind, CancellationToken ct = default);
}
