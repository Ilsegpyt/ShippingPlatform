using System.Linq.Expressions;
using CustomsClearance.Application.CustomsShipments.GetCustomsFilterOptions;
using CustomsClearance.Application.CustomsShipments.Inactive;
using CustomsClearance.Application.CustomsShipments.ReportAccess;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.Abstractions.Repositories;

public interface ICustomsShipmentRepository
{
    void Add(CustomsShipment shipment);

    void AddUpdateLog(CustomsUpdateLog updateLog);

    Task<(IReadOnlyList<CustomsShipment> Items, int TotalCount)> GetPagedAsync(
        ReportType reportType,
        CustomsShipmentStatus status,
        int pageNumber,
        int pageSize,
        string? search = null,
        Expression<Func<CustomsShipment, bool>>? filter = null,
        string? rulesJson = null,
        string? sortBy = null,
        string? sortDirection = null,
        string? createdByUserId = null, // non-null: only shipments created by this user
        CancellationToken ct = default);

    // Distinct values that exist on shipments of one tab (report, status, active / inactive), for rule dropdowns.
    Task<CustomsFilterOptions> GetFilterOptionsAsync(
        ReportType? reportType,
        CustomsShipmentStatus? status,
        bool isDeleted,
        IReadOnlyCollection<ReportType>? reportTypes,
        string? createdByUserId = null, // non-null: only shipments created by this user
        CancellationToken ct = default);

    // Dashboard: all active shipments (Open + Closed), unpaged, with details and containers (no update logs).
    Task<IReadOnlyList<CustomsShipment>> GetForDashboardAsync(
        ReportType? reportType,
        CancellationToken ct = default);

    // Shipments in an Arrival finance approval batch approved at or before approvedAtOrBeforeUtc.
    // Composable (not executed): used inside alert predicates so the D/O alert filters in SQL.
    IQueryable<Guid> ArrivalBatchShipmentIds(DateTime approvedAtOrBeforeUtc);

    // Same set, limited to the given shipments (one page of the table).
    Task<IReadOnlyList<Guid>> GetArrivalBatchShipmentIdsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        DateTime approvedAtOrBeforeUtc,
        CancellationToken ct = default);

    Task<int> CountAsync(
        ReportType reportType,
        CustomsShipmentStatus status,
        Expression<Func<CustomsShipment, bool>> filter,
        CancellationToken ct = default);

    // Inactive (soft-deleted) archive, newest deactivated first. Always paged.
    Task<(IReadOnlyList<CustomsShipment> Items, int TotalCount)> GetInactivePagedAsync(
        CustomsInactiveFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    // Distinct DeletedByName values for the Inactive archive "Inactive by" filter.
    Task<IReadOnlyList<string>> GetInactiveByNamesAsync(
        ReportType? reportType,
        IReadOnlyCollection<ReportType>? reportTypes,
        CancellationToken ct = default);

    // One grouped query: counts per report, status and active/inactive.
    // closedCreatedByUserId non-null: active Closed shipments count only when created by this user.
    Task<IReadOnlyList<CustomsShipmentCountRow>> GetCountsAsync(
        string? closedCreatedByUserId = null,
        CancellationToken ct = default);

    // ReportType of a shipment, active or inactive (report-scope authorization). Null when not found.
    Task<ReportType?> GetReportTypeAsync(
        Guid id,
        CancellationToken ct = default);

    // Status / active flag / creator of a shipment, active or inactive (Closed creator scope). Null when not found.
    Task<CustomsShipmentAccessInfo?> GetAccessInfoAsync(
        Guid id,
        CancellationToken ct = default);

    // Read by id, active or inactive (details drawer).
    Task<CustomsShipment?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);

    // Active or inactive (update history of the Inactive archive).
    Task<bool> ExistsIncludingInactiveAsync(
        Guid id,
        CancellationToken ct = default);

    Task<CustomsShipment?> GetForUpdateAsync(
        Guid id,
        CancellationToken ct = default);

    // FCL Customs Suggestions: active Ocean Import shipments whose suggestion is Pending (oldest first).
    Task<IReadOnlyList<CustomsShipment>> GetPendingFclSuggestionsAsync(
        CancellationToken ct = default);

    Task<int> CountPendingFclSuggestionsAsync(
        CancellationToken ct = default);

    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken ct = default);

    // House ids in order, also for Inactive shipments. Empty for reports without houses.
    Task<IReadOnlyList<Guid>> GetHouseIdsAsync(
        Guid shipmentId,
        CancellationToken ct = default);

    // History of one house; houseId is null for reports without houses.
    Task<IReadOnlyList<CustomsUpdateLog>> GetUpdateLogsAsync(
        Guid shipmentId,
        Guid? houseId,
        CancellationToken ct = default);

    // Uniqueness checks (Open & Closed, same report)
    Task<bool> ShipmentNumberExistsAsync(
        ReportType reportType,
        string shipmentNumber,
        Guid? excludeId = null,
        CancellationToken ct = default);

    Task<bool> CertificateNumberExistsAsync(
        ReportType reportType,
        string certificateNumber,
        Guid? excludeId = null,
        CancellationToken ct = default);

    // Ocean Import: the first of these certificates that an active shipment with the same shipment # already has.
    Task<string?> FindCertificateWithShipmentNumberAsync(
        string shipmentNumber,
        IReadOnlyCollection<string> certificateNumbers,
        Guid excludeShipmentId,
        CancellationToken ct = default);

    // The first of these ACID numbers / HB/Ls used by a house of an active shipment.
    Task<string?> FindExistingAcidNumberAsync(
        IReadOnlyCollection<string> acidNumbers,
        CancellationToken ct = default);

    Task<bool> MblExistsAsync(
        string mbl,
        CancellationToken ct = default);

    Task<string?> FindExistingHblAsync(
        IReadOnlyCollection<string> hbls,
        Guid excludeShipmentId,
        CancellationToken ct = default);

    Task<bool> BookingNumberExistsAsync(
        string bookingNumber,
        CancellationToken ct = default);

    Task<bool> OceanExportCommercialInvoiceNumberExistsAsync(
        string commercialInvoiceNumber,
        CancellationToken ct = default);

    Task<bool> DomesticCommercialInvoiceNumberExistsAsync(
        string commercialInvoiceNumber,
        CancellationToken ct = default);
}
