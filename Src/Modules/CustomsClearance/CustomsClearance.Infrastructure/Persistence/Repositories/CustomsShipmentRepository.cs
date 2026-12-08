using System.Linq.Expressions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Application.CustomsShipments;
using CustomsClearance.Application.CustomsShipments.GetCustomsFilterOptions;
using CustomsClearance.Application.CustomsShipments.Inactive;
using CustomsClearance.Application.CustomsShipments.ReportAccess;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

public sealed class CustomsShipmentRepository(CustomsClearanceDbContext dbContext, TimeProvider clock)
    : ICustomsShipmentRepository
{
    public IQueryable<Guid> ArrivalBatchShipmentIds(DateTime approvedAtOrBeforeUtc) =>
        from i in dbContext.CustomsFinanceApprovalBatchItems
        join b in dbContext.CustomsFinanceApprovalBatches on i.BatchId equals b.Id
        where b.Kind == CustomsFinanceKind.Arrival && b.ApprovedAtUtc <= approvedAtOrBeforeUtc
        select i.ShipmentId;

    public async Task<IReadOnlyList<Guid>> GetArrivalBatchShipmentIdsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        DateTime approvedAtOrBeforeUtc,
        CancellationToken ct = default) =>
        shipmentIds.Count == 0
            ? []
            : await ArrivalBatchShipmentIds(approvedAtOrBeforeUtc)
                .Where(id => shipmentIds.Contains(id))
                .Distinct()
                .ToListAsync(ct);

    public void Add(CustomsShipment shipment)
    {
        dbContext.CustomsShipments.Add(shipment);
    }

    public void AddUpdateLog(CustomsUpdateLog updateLog)
    {
        dbContext.CustomsUpdateLogs.Add(updateLog);
    }

    public async Task<(IReadOnlyList<CustomsShipment> Items, int TotalCount)> GetPagedAsync(
        ReportType reportType,
        CustomsShipmentStatus status,
        int pageNumber,
        int pageSize,
        string? search = null,
        Expression<Func<CustomsShipment, bool>>? filter = null,
        string? rulesJson = null,
        string? sortBy = null,
        string? sortDirection = null,
        string? createdByUserId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.CustomsShipments
            .AsNoTracking()
            .Where(x => x.ReportType == reportType && x.Status == status);

        if (createdByUserId is not null)
            query = query.Where(x => x.CreatedByUserId == createdByUserId);

        // Alert chip, quick search and rules all narrow the same query (AND).
        if (filter is not null)
            query = query.Where(filter);

        query = ApplySearch(query, search);

        var rules = CustomsShipmentQueryRules.BuildRulesPredicate(rulesJson);
        if (rules is not null)
            query = query.Where(rules);

        var totalCount = await query.CountAsync(ct);

        // Sorted in SQL over all pages, before Skip / Take.
        query = CustomsShipmentQueryRules.ApplySort(
            query, reportType, status, sortBy, sortDirection, CustomsCairoTime.Today(clock));

        var items = await query
            .Include(x => x.OceanImportDetails)
            .Include(x => x.OceanExportDetails)
            .Include(x => x.DomesticImportDetails)
            .Include(x => x.Containers.OrderBy(c => c.Ordinal))
            .Include(x => x.Houses.OrderBy(h => h.Ordinal))
                .ThenInclude(h => h.Factory)
            .AsSplitQuery()
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<CustomsShipment>> GetForDashboardAsync(
        ReportType? reportType,
        CancellationToken ct = default)
    {
        // The global query filter already hides inactive (soft-deleted) shipments.
        var query = dbContext.CustomsShipments.AsNoTracking();

        if (reportType is { } rt)
            query = query.Where(x => x.ReportType == rt);

        return await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Include(x => x.OceanImportDetails)
            .Include(x => x.OceanExportDetails)
            .Include(x => x.DomesticImportDetails)
            .Include(x => x.Containers.OrderBy(c => c.Ordinal))
            .Include(x => x.Houses.OrderBy(h => h.Ordinal))
                .ThenInclude(h => h.Factory)
            .AsSplitQuery()
            .ToListAsync(ct);
    }

    public async Task<int> CountAsync(
        ReportType reportType,
        CustomsShipmentStatus status,
        Expression<Func<CustomsShipment, bool>> filter,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .Where(x => x.ReportType == reportType && x.Status == status)
            .Where(filter)
            .CountAsync(ct);
    }

    private static IQueryable<CustomsShipment> ApplySearch(
        IQueryable<CustomsShipment> query,
        string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;

        return query.Where(CustomsShipmentQueryRules.QuickSearch(search.Trim()));
    }

    public async Task<CustomsFilterOptions> GetFilterOptionsAsync(
        ReportType? reportType,
        CustomsShipmentStatus? status,
        bool isDeleted,
        IReadOnlyCollection<ReportType>? reportTypes,
        string? createdByUserId = null,
        CancellationToken ct = default)
    {
        // Values that exist on shipments of this tab only (not the master lookups).
        var query = isDeleted
            ? dbContext.CustomsShipments.IgnoreQueryFilters().AsNoTracking().Where(x => x.IsDeleted)
            : dbContext.CustomsShipments.AsNoTracking();

        if (reportType is { } rt)
            query = query.Where(x => x.ReportType == rt);
        if (reportTypes is not null)
            query = query.Where(x => reportTypes.Contains(x.ReportType));
        if (status is { } st)
            query = query.Where(x => x.Status == st);
        if (createdByUserId is not null)
            query = query.Where(x => x.CreatedByUserId == createdByUserId);

        var hasImport = reportType is null or ReportType.OceanImport &&
                        (reportTypes is null || reportTypes.Contains(ReportType.OceanImport));
        var hasExport = reportType is null or ReportType.OceanExport &&
                        (reportTypes is null || reportTypes.Contains(ReportType.OceanExport));
        var empty = (IReadOnlyList<string>)Array.Empty<string>();

        // Sequential: one DbContext cannot run queries in parallel.
        var clientIds = await query.Select(x => x.ClientId)
            .Union(query.SelectMany(x => x.Houses).Select(h => h.ClientId))
            .ToListAsync(ct);

        var importPods = hasImport ? await DistinctText(query.Select(x => x.OceanImportDetails!.Pod), ct) : empty;
        var exportPods = hasExport ? await DistinctText(query.Select(x => x.OceanExportDetails!.Pod), ct) : empty;
        var pols = hasExport ? await DistinctText(query.Select(x => x.OceanExportDetails!.Pol), ct) : empty;
        var customsAreas = hasExport ? await DistinctText(query.Select(x => x.OceanExportDetails!.CustomsArea), ct) : empty;
        var shippingLines = hasImport ? await DistinctText(query.Select(x => x.OceanImportDetails!.ShippingLine), ct) : empty;
        var terminals = hasImport ? await DistinctText(query.Select(x => x.OceanImportDetails!.Terminal), ct) : empty;
        var tracks = hasImport ? await DistinctText(query.SelectMany(x => x.Houses).Select(h => h.Track), ct) : empty;
        var currentStages = hasImport ? await DistinctText(query.SelectMany(x => x.Houses).Select(h => h.CurrentStage), ct) : empty;

        var factories = hasImport ? await DistinctText(query.SelectMany(x => x.Houses).Select(h => h.Factory!.Name), ct) : empty;

        // In enum order, not alphabetical. Shipments created before types existed have none.
        var shipmentTypes = hasImport
            ? (await query
                    .Where(x => x.OceanImportDetails!.ShipmentType != null)
                    .Select(x => x.OceanImportDetails!.ShipmentType!.Value)
                    .Distinct()
                    .ToListAsync(ct))
                .Order()
                .Select(x => x.ToString())
                .ToList()
            : empty;

        var containerTypes = new List<string>();
        if (hasImport) containerTypes.AddRange(await DistinctText(query.Select(x => x.OceanImportDetails!.ContainerType), ct));
        if (hasExport) containerTypes.AddRange(await DistinctText(query.Select(x => x.OceanExportDetails!.ContainerType), ct));
        if (hasImport || hasExport)
            containerTypes.AddRange(await DistinctText(query.SelectMany(x => x.Containers).Select(c => (string?)c.ContainerType), ct));

        var clearanceTypes = new List<string>();
        if (hasImport)
            clearanceTypes.AddRange((await query
                    .Where(x => x.OceanImportDetails != null)
                    .Select(x => x.OceanImportDetails!.ClearanceType)
                    .Distinct()
                    .ToListAsync(ct))
                .Select(x => x.ToString()));
        if (hasExport)
            clearanceTypes.AddRange((await query
                    .Where(x => x.OceanExportDetails != null)
                    .Select(x => x.OceanExportDetails!.ClearanceType)
                    .Distinct()
                    .ToListAsync(ct))
                .Select(x => x.ToString()));

        var certificationTypes = new List<string>();
        if (hasExport)
            certificationTypes.AddRange((await query
                    .Where(x => x.OceanExportDetails != null)
                    .Select(x => x.OceanExportDetails!.CertificationType)
                    .Distinct()
                    .ToListAsync(ct))
                .Select(x => x.ToString()));

        return new CustomsFilterOptions(
            clientIds,
            Merge(importPods, exportPods),
            pols,
            shippingLines,
            terminals,
            Merge(containerTypes),
            Merge(clearanceTypes),
            tracks,
            currentStages,
            customsAreas,
            Merge(certificationTypes),
            shipmentTypes,
            factories);
    }

    private static async Task<IReadOnlyList<string>> DistinctText(IQueryable<string?> values, CancellationToken ct) =>
        await values
            .Where(v => v != null && v.Trim() != "")
            .Select(v => v!.Trim())
            .Distinct()
            .OrderBy(v => v)
            .ToListAsync(ct);

    private static IReadOnlyList<string> Merge(params IEnumerable<string>[] lists) =>
        lists.SelectMany(x => x)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public async Task<(IReadOnlyList<CustomsShipment> Items, int TotalCount)> GetInactivePagedAsync(
        CustomsInactiveFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.IsDeleted);

        if (filter.ReportType is { } reportType)
            query = query.Where(x => x.ReportType == reportType);

        if (filter.ReportTypes is { } reportTypes)
            query = query.Where(x => reportTypes.Contains(x.ReportType));

        if (!string.IsNullOrWhiteSpace(filter.InactiveBy))
        {
            var by = filter.InactiveBy.Trim();
            query = query.Where(x => x.DeletedByName == by);
        }

        if (filter.DateType == CustomsInactiveDateType.Created)
        {
            if (filter.FromUtc is { } from)
                query = query.Where(x => x.CreatedAtUtc >= from);
            if (filter.ToUtcExclusive is { } to)
                query = query.Where(x => x.CreatedAtUtc < to);
        }
        else
        {
            if (filter.FromUtc is { } from)
                query = query.Where(x => (x.DeletedAtUtc ?? x.CreatedAtUtc) >= from);
            if (filter.ToUtcExclusive is { } to)
                query = query.Where(x => (x.DeletedAtUtc ?? x.CreatedAtUtc) < to);
        }

        query = ApplySearch(query, filter.Search)
            .OrderByDescending(x => x.DeletedAtUtc ?? x.CreatedAtUtc)
            .ThenByDescending(x => x.Id);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Include(x => x.OceanImportDetails)
            .Include(x => x.OceanExportDetails)
            .Include(x => x.DomesticImportDetails)
            .Include(x => x.Containers.OrderBy(c => c.Ordinal))
            .Include(x => x.Houses.OrderBy(h => h.Ordinal))
                .ThenInclude(h => h.Factory)
            .AsSplitQuery()
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<string>> GetInactiveByNamesAsync(
        ReportType? reportType,
        IReadOnlyCollection<ReportType>? reportTypes,
        CancellationToken ct = default)
    {
        var query = dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.IsDeleted && x.DeletedByName != null && x.DeletedByName != "");

        if (reportType is { } rt)
            query = query.Where(x => x.ReportType == rt);
        if (reportTypes is not null)
            query = query.Where(x => reportTypes.Contains(x.ReportType));

        return await query
            .Select(x => x.DeletedByName!)
            .Distinct()
            .OrderBy(x => x)
            .Take(200)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CustomsShipmentCountRow>> GetCountsAsync(
        string? closedCreatedByUserId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AsNoTracking();

        // Open and Inactive stay department-wide; active Closed only the caller's own.
        if (closedCreatedByUserId is not null)
            query = query.Where(x =>
                x.IsDeleted ||
                x.Status != CustomsShipmentStatus.Closed ||
                x.CreatedByUserId == closedCreatedByUserId);

        return await query
            .GroupBy(x => new { x.ReportType, x.Status, x.IsDeleted })
            .Select(g => new CustomsShipmentCountRow(g.Key.ReportType, g.Key.Status, g.Key.IsDeleted, g.Count()))
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsIncludingInactiveAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AnyAsync(x => x.Id == id, ct);
    }

    public async Task<ReportType?> GetReportTypeAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => (ReportType?)x.ReportType)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<CustomsShipmentAccessInfo?> GetAccessInfoAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CustomsShipmentAccessInfo(x.Status, x.IsDeleted, x.CreatedByUserId))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<CustomsShipment?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.OceanImportDetails)
            .Include(x => x.OceanExportDetails)
            .Include(x => x.DomesticImportDetails)
            .Include(x => x.Containers.OrderBy(c => c.Ordinal))
            .Include(x => x.Houses.OrderBy(h => h.Ordinal))
                .ThenInclude(h => h.Factory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<CustomsShipment?> GetForUpdateAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .Include(x => x.OceanImportDetails)
            .Include(x => x.OceanExportDetails)
            .Include(x => x.DomesticImportDetails)
            .Include(x => x.Containers)
            .Include(x => x.Houses)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    // The global query filter already hides inactive (soft-deleted) shipments.
    private IQueryable<CustomsShipment> PendingFclSuggestions() =>
        dbContext.CustomsShipments
            .AsNoTracking()
            .Where(x => x.ReportType == ReportType.OceanImport &&
                        !x.IsDeleted &&
                        x.OceanImportDetails != null &&
                        x.OceanImportDetails.FclSuggestionStatus == FclSuggestionStatus.Pending);

    public async Task<IReadOnlyList<CustomsShipment>> GetPendingFclSuggestionsAsync(
        CancellationToken ct = default)
    {
        return await PendingFclSuggestions()
            .OrderBy(x => x.OceanImportDetails!.FclSuggestedAtUtc)
            .Include(x => x.OceanImportDetails)
            .Include(x => x.Containers.OrderBy(c => c.Ordinal))
            .Include(x => x.Houses.OrderBy(h => h.Ordinal))
                .ThenInclude(h => h.Factory)
            .AsSplitQuery()
            .ToListAsync(ct);
    }

    public Task<int> CountPendingFclSuggestionsAsync(
        CancellationToken ct = default) =>
        PendingFclSuggestions().CountAsync(ct);

    public async Task<bool> ExistsAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<Guid>> GetHouseIdsAsync(
        Guid shipmentId,
        CancellationToken ct = default)
    {
        return await dbContext.OceanImportHouses
            .Where(x => x.ShipmentId == shipmentId)
            .OrderBy(x => x.Ordinal)
            .Select(x => x.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CustomsUpdateLog>> GetUpdateLogsAsync(
        Guid shipmentId,
        Guid? houseId,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsUpdateLogs
            .AsNoTracking()
            .Where(x => x.ShipmentId == shipmentId && x.HouseId == houseId)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<bool> ShipmentNumberExistsAsync(
        ReportType reportType,
        string shipmentNumber,
        Guid? excludeId = null,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x =>
                x.ReportType == reportType &&
                x.ShipmentNumber == shipmentNumber &&
                x.Id != excludeId,
                ct);
    }

    public async Task<bool> CertificateNumberExistsAsync(
        ReportType reportType,
        string certificateNumber,
        Guid? excludeId = null,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x =>
                x.ReportType == reportType &&
                x.CertificateNumber == certificateNumber &&
                x.Id != excludeId,
                ct);
    }

    public async Task<string?> FindExistingAcidNumberAsync(
        IReadOnlyCollection<string> acidNumbers,
        CancellationToken ct = default)
    {
        return await dbContext.OceanImportHouses
            .Where(x => !x.IsDeleted && acidNumbers.Contains(x.AcidNumber!))
            .Select(x => x.AcidNumber)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> MblExistsAsync(
        string mbl,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x => x.OceanImportDetails != null && x.OceanImportDetails.Mbl == mbl, ct);
    }

    public async Task<string?> FindExistingHblAsync(
        IReadOnlyCollection<string> hbls,
        Guid excludeShipmentId,
        CancellationToken ct = default)
    {
        return await dbContext.OceanImportHouses
            .Where(x => !x.IsDeleted && x.ShipmentId != excludeShipmentId && hbls.Contains(x.Hbl!))
            .Select(x => x.Hbl)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> BookingNumberExistsAsync(
        string bookingNumber,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x => x.OceanExportDetails != null && x.OceanExportDetails.BookingNumber == bookingNumber, ct);
    }

    public async Task<bool> OceanExportCommercialInvoiceNumberExistsAsync(
        string commercialInvoiceNumber,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x => x.OceanExportDetails != null && x.OceanExportDetails.CommercialInvoiceNumber == commercialInvoiceNumber, ct);
    }

    public async Task<bool> DomesticCommercialInvoiceNumberExistsAsync(
        string commercialInvoiceNumber,
        CancellationToken ct = default)
    {
        return await dbContext.CustomsShipments
            .AnyAsync(x => x.DomesticImportDetails != null && x.DomesticImportDetails.CommercialInvoiceNumber == commercialInvoiceNumber, ct);
    }
}
