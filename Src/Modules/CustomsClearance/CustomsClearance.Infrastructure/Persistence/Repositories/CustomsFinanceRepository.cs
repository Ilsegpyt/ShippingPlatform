using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Application.CustomsShipments.Finance;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

public sealed class CustomsFinanceRepository(CustomsClearanceDbContext dbContext)
    : ICustomsFinanceRepository
{
    private static readonly string[] ReleaseStages = CustomsReleaseStage.Qualifying.ToArray();
    private static readonly string[] RequestStages = CustomsReleaseStage.Request.ToArray();

    private sealed class Source
    {
        public CustomsShipment Shipment { get; init; } = null!;
        public DateOnly EtaDate { get; init; }
        public DateOnly? AtaDate { get; init; }
        public string Mbl { get; init; } = null!;
        public string? ShippingLine { get; init; }
        public string? CurrentStage { get; init; }
        public string? Track { get; init; }
        public CustomsFinanceRequest? Finance { get; init; }
    }

    public void Add(CustomsFinanceRequest request)
    {
        dbContext.CustomsFinanceRequests.Add(request);
    }

    public void AddItem(CustomsFinanceRequestItem item)
    {
        dbContext.CustomsFinanceRequestItems.Add(item);
    }

    public void RemoveItem(CustomsFinanceRequestItem item)
    {
        dbContext.CustomsFinanceRequestItems.Remove(item);
    }

    public void AddExtraAmount(CustomsFinanceExtraAmount amount)
    {
        dbContext.CustomsFinanceExtraAmounts.Add(amount);
    }

    public void RemoveExtraAmount(CustomsFinanceExtraAmount amount)
    {
        dbContext.CustomsFinanceExtraAmounts.Remove(amount);
    }

    public void AddBatch(CustomsFinanceApprovalBatch batch)
    {
        dbContext.CustomsFinanceApprovalBatches.Add(batch);
    }

    public Task<CustomsFinanceRequest?> GetForUpdateAsync(
        Guid shipmentId,
        CustomsFinanceKind kind,
        CancellationToken ct = default) =>
        dbContext.CustomsFinanceRequests
            .Include(x => x.Items)
            .ThenInclude(i => i.ExtraAmounts)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.ShipmentId == shipmentId && x.Kind == kind, ct);

    public async Task<IReadOnlyList<CustomsFinanceRequest>> GetManyForUpdateAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CustomsFinanceKind kind,
        CancellationToken ct = default) =>
        await dbContext.CustomsFinanceRequests
            .Include(x => x.Items)
            .ThenInclude(i => i.ExtraAmounts)
            .Where(x => x.Kind == kind && shipmentIds.Contains(x.ShipmentId))
            .AsSplitQuery()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CustomsFinanceBatchShipment>> GetOpenOceanImportShipmentsAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default) =>
        await dbContext.CustomsShipments
            .AsNoTracking()
            .Where(s => shipmentIds.Contains(s.Id)
                        && s.ReportType == ReportType.OceanImport
                        && s.Status == CustomsShipmentStatus.Open)
            .Select(s => new CustomsFinanceBatchShipment(
                s.Id,
                s.ShipmentNumber,
                s.ClientId,
                s.OceanImportDetails!.Mbl,
                s.OceanImportDetails.ShippingLine,
                s.OceanImportDetails.EtaDate,
                s.OceanImportDetails.AtaDate))
            .ToListAsync(ct);

    public Task<bool> IsOpenOceanImportAsync(Guid shipmentId, CancellationToken ct = default) =>
        dbContext.CustomsShipments.AnyAsync(
            x => x.Id == shipmentId
                 && x.ReportType == ReportType.OceanImport
                 && x.Status == CustomsShipmentStatus.Open,
            ct);

    public async Task<(IReadOnlyList<CustomsFinanceRow> Items, int TotalCount, CustomsFinanceTotals Totals)> GetPagedAsync(
        CustomsFinanceKind kind,
        CustomsFinanceTab tab,
        DateOnly today,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = ApplySearch(ForTab(kind, tab, today), search);

        var totalCount = await query.CountAsync(ct);

        // Totals for every tab (Excluded included, harmless), summed in SQL from the tab's request items:
        // base currencies from the item columns, extras grouped by code.
        var totals = CustomsFinanceTotals.Empty;
        if (totalCount > 0)
        {
            var financeIds = query.Where(x => x.Finance != null).Select(x => x.Finance!.Id);
            var tabItems = dbContext.CustomsFinanceRequestItems
                .AsNoTracking()
                .Where(i => financeIds.Contains(i.FinanceRequestId));

            var sums = await tabItems
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Egp = g.Sum(i => i.Egp),
                    Eur = g.Sum(i => i.Eur),
                    Usd = g.Sum(i => i.Usd),
                })
                .FirstOrDefaultAsync(ct);

            var extras = await (
                    from e in dbContext.CustomsFinanceExtraAmounts.AsNoTracking()
                    join i in tabItems on e.FinanceRequestItemId equals i.Id
                    select e)
                .GroupBy(e => e.CurrencyCode)
                .Select(g => new { Code = g.Key, Total = g.Sum(e => e.Amount) })
                .ToListAsync(ct);

            totals = new CustomsFinanceTotals(
                sums?.Egp,
                sums?.Eur,
                sums?.Usd,
                extras.OrderBy(x => x.Code, StringComparer.Ordinal).ToDictionary(x => x.Code, x => x.Total));
        }

        var ordered = tab switch
        {
            CustomsFinanceTab.Approved => query
                .OrderByDescending(x => x.Finance!.ApprovedAtUtc)
                .ThenBy(x => x.EtaDate),
            CustomsFinanceTab.Excluded => query
                .OrderByDescending(x => x.Finance!.UpdatedAtUtc)
                .ThenBy(x => x.EtaDate),
            _ when kind == CustomsFinanceKind.Release => query
                .OrderBy(x => x.AtaDate)
                .ThenBy(x => x.Shipment.ShipmentNumber),
            _ => query
                .OrderBy(x => x.EtaDate)
                .ThenBy(x => x.Shipment.ShipmentNumber),
        };

        var page = await ordered
            .ThenBy(x => x.Shipment.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Shipment.Id,
                x.Shipment.ShipmentNumber,
                x.Shipment.ClientId,
                x.Shipment.CertificateNumber,
                x.Mbl,
                x.ShippingLine,
                x.EtaDate,
                x.AtaDate,
                x.CurrentStage,
                FinanceId = x.Finance == null ? (Guid?)null : x.Finance.Id,
                Status = x.Finance == null ? (CustomsFinanceStatus?)null : x.Finance.Status,
                DeferredUntilDate = x.Finance == null ? null : x.Finance.DeferredUntilDate,
                Note = x.Finance == null ? null : x.Finance.Note,
                ApprovedAtUtc = x.Finance == null ? null : x.Finance.ApprovedAtUtc,
                ApprovedByName = x.Finance == null ? null : x.Finance.ApprovedByName,
                UpdatedAtUtc = x.Finance == null ? (DateTime?)null : x.Finance.UpdatedAtUtc,
                UpdatedByName = x.Finance == null ? null : x.Finance.UpdatedByName,
            })
            .ToListAsync(ct);

        var pageFinanceIds = page.Where(x => x.FinanceId != null).Select(x => x.FinanceId!.Value).ToList();
        // Items (with extras) of every request on the page in one round trip; shipment extras are their sums.
        var pageItems = pageFinanceIds.Count == 0
            ? []
            : await dbContext.CustomsFinanceRequestItems
                .AsNoTracking()
                .Include(i => i.ExtraAmounts)
                .Where(i => pageFinanceIds.Contains(i.FinanceRequestId))
                .AsSplitQuery()
                .ToListAsync(ct);

        var itemsByFinance = pageItems
            .GroupBy(i => i.FinanceRequestId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CustomsFinanceItemDto>)g
                    .OrderBy(i => i.Ordinal)
                    .Select(i => new CustomsFinanceItemDto(
                        i.Id,
                        i.Ordinal,
                        kind == CustomsFinanceKind.Arrival ? CustomsFinanceItem.Arrival : i.ItemName,
                        i.Egp,
                        i.Eur,
                        i.Usd,
                        SortedExtras(i.ExtraAmounts)))
                    .ToList());

        IReadOnlyList<CustomsFinanceItemDto> noItems = [];

        // Shipment amounts = sums across the shipment's items (null when no item has that currency).
        var items = page
            .Select(x =>
            {
                var financeItems = x.FinanceId is { } fid && itemsByFinance.TryGetValue(fid, out var found) ? found : noItems;
                return new CustomsFinanceRow(
                    x.Id,
                    x.ShipmentNumber,
                    x.ClientId,
                    x.CertificateNumber,
                    x.Mbl,
                    x.ShippingLine,
                    x.EtaDate,
                    x.AtaDate,
                    x.CurrentStage,
                    kind,
                    x.Status,
                    x.DeferredUntilDate,
                    x.Note,
                    x.ApprovedAtUtc,
                    x.ApprovedByName,
                    x.UpdatedAtUtc,
                    x.UpdatedByName,
                    SumOrNull(financeItems.Select(i => i.Egp)),
                    SumOrNull(financeItems.Select(i => i.Eur)),
                    SumOrNull(financeItems.Select(i => i.Usd)),
                    financeItems
                        .SelectMany(i => i.ExtraAmounts)
                        .GroupBy(e => e.Key, StringComparer.Ordinal)
                        .OrderBy(g => g.Key, StringComparer.Ordinal)
                        .ToDictionary(g => g.Key, g => g.Sum(e => e.Value), StringComparer.Ordinal),
                    financeItems);
            })
            .ToList();

        return (items, totalCount, totals);
    }

    private static IReadOnlyDictionary<string, decimal> SortedExtras(IEnumerable<CustomsFinanceExtraAmount> extras) =>
        extras
            .OrderBy(e => e.CurrencyCode, StringComparer.Ordinal)
            .ToDictionary(e => e.CurrencyCode, e => e.Amount, StringComparer.Ordinal);

    private static decimal? SumOrNull(IEnumerable<decimal?> values)
    {
        decimal? total = null;
        foreach (var value in values)
            if (value is { } v)
                total = (total ?? 0) + v;
        return total;
    }

    private static IQueryable<Source> ApplySearch(IQueryable<Source> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;

        var term = search.Trim();
        return query.Where(x =>
            (x.Shipment.ShipmentNumber != null && x.Shipment.ShipmentNumber.Contains(term)) ||
            (x.Shipment.CertificateNumber != null && x.Shipment.CertificateNumber.Contains(term)) ||
            (x.ShippingLine != null && x.ShippingLine.Contains(term)) ||
            x.Mbl.Contains(term));
    }

    public Task<int> CountAsync(
        CustomsFinanceKind kind,
        CustomsFinanceTab tab,
        DateOnly today,
        CancellationToken ct = default) =>
        ForTab(kind, tab, today).CountAsync(ct);

    // Open Ocean Import shipments (inactive ones are hidden by the global query filter) with their finance row of this kind, if any.
    private IQueryable<Source> ForTab(CustomsFinanceKind kind, CustomsFinanceTab tab, DateOnly today)
    {
        var finances = dbContext.CustomsFinanceRequests.AsNoTracking().Where(f => f.Kind == kind);

        var query =
            from s in dbContext.CustomsShipments.AsNoTracking()
            where s.ReportType == ReportType.OceanImport && s.Status == CustomsShipmentStatus.Open
            join f in finances on s.Id equals f.ShipmentId into finance
            from f in finance.DefaultIfEmpty()
            select new Source
            {
                Shipment = s,
                EtaDate = s.OceanImportDetails!.EtaDate,
                AtaDate = s.OceanImportDetails.AtaDate,
                Mbl = s.OceanImportDetails.Mbl,
                ShippingLine = s.OceanImportDetails.ShippingLine,
                CurrentStage = s.OceanImportDetails.CurrentStage,
                Track = s.OceanImportDetails.Track,
                Finance = f,
            };

        // Approved / Excluded are the same for both kinds.
        switch (tab)
        {
            case CustomsFinanceTab.Approved:
                return query.Where(x =>
                    x.Finance != null && x.Finance.Status == CustomsFinanceStatus.Approved);
            case CustomsFinanceTab.Excluded:
                return query.Where(x =>
                    x.Finance != null &&
                    (x.Finance.Status == CustomsFinanceStatus.OnHold ||
                     (x.Finance.Status == CustomsFinanceStatus.Deferred && x.Finance.DeferredUntilDate > today)));
        }

        if (kind == CustomsFinanceKind.Release)
        {
            // 15-day window starting on ATA (inclusive): AtaDate <= today <= AtaDate + 15.
            // Qualifies by a release stage, or (Blue / Green track) from the day after ATA without any stage.
            var windowStart = today.AddDays(-CustomsFinanceWindow.ForecastDays);
            var yesterday = today.AddDays(-1);
            const string blue = OceanImportTrack.Blue;
            const string green = OceanImportTrack.Green;

            return tab switch
            {
                CustomsFinanceTab.Forecast => query.Where(x =>
                    x.AtaDate != null && x.AtaDate >= windowStart &&
                    ((x.AtaDate <= today && x.CurrentStage != null && ReleaseStages.Contains(x.CurrentStage.Trim())) ||
                     (x.AtaDate <= yesterday && (x.Track == blue || x.Track == green)))),
                CustomsFinanceTab.Request => query.Where(x =>
                    ((x.Finance == null || x.Finance.Status == CustomsFinanceStatus.Draft) &&
                     x.CurrentStage != null && RequestStages.Contains(x.CurrentStage.Trim())) ||
                    (x.Finance != null && x.Finance.Status == CustomsFinanceStatus.Pending) ||
                    (x.Finance != null && x.Finance.Status == CustomsFinanceStatus.Deferred && x.Finance.DeferredUntilDate <= today)),
                _ => query.Where(_ => false),
            };
        }

        var tomorrow = today.AddDays(1);
        var forecastEnd = today.AddDays(CustomsFinanceWindow.ForecastDays);

        return tab switch
        {
            CustomsFinanceTab.Forecast => query.Where(x => x.EtaDate >= today && x.EtaDate <= forecastEnd),
            CustomsFinanceTab.Request => query.Where(x =>
                // Draft (amounts saved from Forecast) counts as "no decision yet": it joins the list only when ETA is tomorrow.
                ((x.Finance == null || x.Finance.Status == CustomsFinanceStatus.Draft) && x.EtaDate == tomorrow) ||
                (x.Finance != null && x.Finance.Status == CustomsFinanceStatus.Pending) ||
                (x.Finance != null && x.Finance.Status == CustomsFinanceStatus.Deferred && x.Finance.DeferredUntilDate <= today)),
            _ => query.Where(_ => false),
        };
    }

    // ---------- approval batches (History) ----------
    public async Task<IReadOnlyList<string>> GetBatchReferencesAsync(string prefix, CancellationToken ct = default) =>
        await dbContext.CustomsFinanceApprovalBatches
            .AsNoTracking()
            .Where(b => b.ReferenceNumber.StartsWith(prefix))
            .Select(b => b.ReferenceNumber)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<CustomsFinanceApprovalBatch> Items, int TotalCount)> GetHistoryPagedAsync(
        CustomsFinanceKind kind,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = dbContext.CustomsFinanceApprovalBatches.AsNoTracking().Where(b => b.Kind == kind);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b =>
                b.ReferenceNumber.Contains(term) ||
                b.ApprovedByName.Contains(term) ||
                b.Items.Any(i =>
                    (i.ShipmentNumber != null && i.ShipmentNumber.Contains(term)) ||
                    i.Mbl.Contains(term)));
        }

        var totalCount = await query.CountAsync(ct);

        var ids = await query
            .OrderByDescending(b => b.ApprovedAtUtc)
            .ThenByDescending(b => b.ReferenceNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(b => b.Id)
            .ToListAsync(ct);

        if (ids.Count == 0)
            return ([], totalCount);

        var batches = await dbContext.CustomsFinanceApprovalBatches
            .AsNoTracking()
            .Include(b => b.Items)
            .ThenInclude(i => i.Lines)
            .Where(b => ids.Contains(b.Id))
            .AsSplitQuery()
            .ToListAsync(ct);

        var order = ids.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
        return (batches.OrderBy(b => order[b.Id]).ToList(), totalCount);
    }

    public Task<int> CountHistoryAsync(CustomsFinanceKind kind, CancellationToken ct = default) =>
        dbContext.CustomsFinanceApprovalBatches.CountAsync(b => b.Kind == kind, ct);
}
