using CustomsClearance.Application.CustomsShipments.Finance;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.Abstractions.Repositories;

public interface ICustomsFinanceRepository
{
    void Add(CustomsFinanceRequest request);

    void AddItem(CustomsFinanceRequestItem item);

    void RemoveItem(CustomsFinanceRequestItem item);

    void AddExtraAmount(CustomsFinanceExtraAmount amount);

    void RemoveExtraAmount(CustomsFinanceExtraAmount amount);

    void AddBatch(CustomsFinanceApprovalBatch batch);

    // Tracked, with Items and their ExtraAmounts.
    Task<CustomsFinanceRequest?> GetForUpdateAsync(Guid shipmentId, CustomsFinanceKind kind, CancellationToken ct = default);

    // Tracked, with Items and their ExtraAmounts.
    Task<IReadOnlyList<CustomsFinanceRequest>> GetManyForUpdateAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CustomsFinanceKind kind,
        CancellationToken ct = default);

    // Snapshot data of Open Ocean Import shipments (inactive ones are hidden).
    Task<IReadOnlyList<CustomsFinanceBatchShipment>> GetOpenOceanImportShipmentsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default);

    // Distinct clients of each shipment's houses, first house first (inactive shipments included).
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetHouseClientIdsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default);

    // Active (not inactive), Open, Ocean Import.
    Task<bool> IsOpenOceanImportAsync(Guid shipmentId, CancellationToken ct = default);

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
