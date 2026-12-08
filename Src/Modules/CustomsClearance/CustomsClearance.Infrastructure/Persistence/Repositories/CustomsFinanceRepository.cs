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

    // One list row: a shipment (Arrival) or a house (Release).
    private sealed class Source
    {
        public Guid Id { get; init; }
        public CustomsShipment Shipment { get; init; } = null!;
        public short? HouseOrdinal { get; init; }
        public Guid ClientId { get; init; }
        public string? CertificateNumber { get; init; }
        public string? Track { get; init; }
        public DateOnly EtaDate { get; init; }
        public DateOnly? AtaDate { get; init; }
        public string Mbl { get; init; } = null!;
        public string? ShippingLine { get; init; }
        public string? CurrentStage { get; init; }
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
        Guid id,
        CustomsFinanceKind kind,
        CancellationToken ct = default) =>
        ForUpdate([id], kind).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CustomsFinanceRequest>> GetManyForUpdateAsync(
        IReadOnlyCollection<Guid> ids,
        CustomsFinanceKind kind,
        CancellationToken ct = default) =>
        await ForUpdate(ids, kind).ToListAsync(ct);

    private IQueryable<CustomsFinanceRequest> ForUpdate(IReadOnlyCollection<Guid> ids, CustomsFinanceKind kind)
    {
        var requests = dbContext.CustomsFinanceRequests
            .Include(x => x.Items)
            .ThenInclude(i => i.ExtraAmounts)
            .Where(x => x.Kind == kind)
            .AsSplitQuery();

        return kind == CustomsFinanceKind.Release
            ? requests.Where(x => x.HouseId != null && ids.Contains(x.HouseId.Value))
            : requests.Where(x => ids.Contains(x.ShipmentId));
    }

    public async Task<IReadOnlyList<CustomsFinanceTarget>> GetOpenTargetsAsync(
        IReadOnlyCollection<Guid> ids,
        CustomsFinanceKind kind,
        CancellationToken ct = default) =>
        await ActiveRows(kind)
            .Where(x => ids.Contains(x.Id))
            .Select(x => new CustomsFinanceTarget(
                x.Id,
                x.Shipment.Id,
                x.HouseOrdinal == null ? null : x.Id,
                x.Shipment.ShipmentNumber,
                x.ClientId,
                x.Mbl,
                x.ShippingLine,
                x.EtaDate,
                x.AtaDate,
                x.Shipment.Status == CustomsShipmentStatus.Closed))
            .ToListAsync(ct);

    public async Task<CustomsFinanceTarget?> GetOpenTargetAsync(
        Guid id,
        CustomsFinanceKind kind,
        CancellationToken ct = default) =>
        (await GetOpenTargetsAsync([id], kind, ct)).SingleOrDefault();

    public async Task<ILookup<Guid, CustomsFinanceHouse>> GetHousesAsync(
        IReadOnlyCollection<Guid> shipmentIds,
        CancellationToken ct = default) =>
        (await dbContext.OceanImportHouses
            .AsNoTracking()
            .Where(h => shipmentIds.Contains(h.ShipmentId))
            .OrderBy(h => h.Ordinal)
            .Select(h => new CustomsFinanceHouse(h.Id, h.ShipmentId, h.Ordinal, h.ClientId))
            .ToListAsync(ct))
        .ToLookup(h => h.ShipmentId);

    public async Task<(IReadOnlyList<CustomsFinanceRow> Items, int TotalCount, CustomsFinanceTotals Totals)> GetPagedAsync(
        CustomsFinanceKind kind,
        CustomsFinanceTab tab,
        DateOnly today,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = ApplySearch(ForTab(kind, tab, today), kind, search);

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
            // Request list by priority: came back from Excluded (due or restored), or Arrival left without a decision
            // past its day, then the new requests; oldest ATA / ETA first in each group.
            CustomsFinanceTab.Request when kind == CustomsFinanceKind.Release => query
                .OrderBy(x => x.Finance != null &&
                              (x.Finance.Status == CustomsFinanceStatus.Pending || x.Finance.Status == CustomsFinanceStatus.Deferred) ? 0 : 1)
                .ThenBy(x => x.AtaDate)
                .ThenBy(x => x.Shipment.ShipmentNumber),
            CustomsFinanceTab.Request => query
                .OrderBy(x => x.EtaDate <= today ||
                              (x.Finance != null &&
                               (x.Finance.Status == CustomsFinanceStatus.Pending || x.Finance.Status == CustomsFinanceStatus.Deferred)) ? 0 : 1)
                .ThenBy(x => x.EtaDate)
                .ThenBy(x => x.Shipment.ShipmentNumber),
            CustomsFinanceTab.Approved => query
                .OrderByDescending(x => x.Finance!.ApprovedAtUtc)
                .ThenBy(x => x.EtaDate),
            // Excluded from Approved Requests first: the Finance Request owner has to see them.
            CustomsFinanceTab.Excluded => query
                .OrderBy(x => x.Finance!.ReturnedAtUtc != null ? 0 : 1)
                .ThenByDescending(x => x.Finance!.UpdatedAtUtc)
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
            .ThenBy(x => x.HouseOrdinal)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                ShipmentId = x.Shipment.Id,
                x.HouseOrdinal,
                x.Shipment.ShipmentNumber,
                x.ClientId,
                x.CertificateNumber,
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
                ReturnedAtUtc = x.Finance == null ? null : x.Finance.ReturnedAtUtc,
                ReturnedByName = x.Finance == null ? null : x.Finance.ReturnedByName,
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

        var houses = await GetHousesAsync(page.Select(x => x.ShipmentId).Distinct().ToList(), ct);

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
                    x.ReturnedAtUtc,
                    x.ReturnedByName,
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
                    financeItems,
                    kind == CustomsFinanceKind.Release ? [x.ClientId] : CustomsFinanceBatchMapping.ClientIds(houses[x.ShipmentId]),
                    x.ShipmentId,
                    x.HouseOrdinal,
                    houses[x.ShipmentId].Count());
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

    private static IQueryable<Source> ApplySearch(IQueryable<Source> query, CustomsFinanceKind kind, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;

        var term = search.Trim();
        var perHouse = kind == CustomsFinanceKind.Release;
        return query.Where(x =>
            (x.Shipment.ShipmentNumber != null && x.Shipment.ShipmentNumber.Contains(term)) ||
            (perHouse && x.CertificateNumber != null && x.CertificateNumber.Contains(term)) ||
            (!perHouse && x.Shipment.Houses.Any(h => h.CertificateNumber != null && h.CertificateNumber.Contains(term))) ||
            (x.ShippingLine != null && x.ShippingLine.Contains(term)) ||
            x.Mbl.Contains(term));
    }

    public Task<int> CountAsync(
        CustomsFinanceKind kind,
        CustomsFinanceTab tab,
        DateOnly today,
        CancellationToken ct = default) =>
        ForTab(kind, tab, today).CountAsync(ct);

    public Task<int> CountReturnedAsync(
        CustomsFinanceKind kind,
        CustomsFinanceTab tab,
        DateOnly today,
        CancellationToken ct = default) =>
        ForTab(kind, tab, today).CountAsync(x => x.Finance != null && x.Finance.ReturnedAtUtc != null, ct);

    // Ocean Import rows finance can work on (inactive shipments are hidden by the global query filter), with the finance
    // request of this kind, if any: one row per shipment for Arrival, one row per house for Release.
    // A Closed shipment keeps only a request that reached Approved Requests (or was excluded from there) and is not in
    // History yet, so closing never hides a request that still needs a decision.
    private IQueryable<Source> ActiveRows(CustomsFinanceKind kind) =>
        Rows(kind).Where(x =>
            x.Shipment.Status == CustomsShipmentStatus.Open ||
            (x.Shipment.Status == CustomsShipmentStatus.Closed && x.Finance != null &&
             (x.Finance.Status == CustomsFinanceStatus.Approved ||
              (x.Finance.ReturnedAtUtc != null && x.Finance.Status != CustomsFinanceStatus.Disbursed))));

    private IQueryable<Source> Rows(CustomsFinanceKind kind)
    {
        var finances = dbContext.CustomsFinanceRequests.AsNoTracking().Where(f => f.Kind == kind);
        var shipments = dbContext.CustomsShipments
            .AsNoTracking()
            .Where(s => s.ReportType == ReportType.OceanImport);

        return kind == CustomsFinanceKind.Release
            ? from s in shipments
              join h in dbContext.OceanImportHouses.AsNoTracking() on s.Id equals h.ShipmentId
              join f in finances on h.Id equals f.HouseId into finance
              from f in finance.DefaultIfEmpty()
              select new Source
              {
                  Id = h.Id,
                  Shipment = s,
                  HouseOrdinal = h.Ordinal,
                  ClientId = h.ClientId,
                  CertificateNumber = h.CertificateNumber,
                  Track = h.Track,
                  EtaDate = s.OceanImportDetails!.EtaDate,
                  AtaDate = s.OceanImportDetails.AtaDate,
                  Mbl = s.OceanImportDetails.Mbl,
                  ShippingLine = s.OceanImportDetails.ShippingLine,
                  CurrentStage = h.CurrentStage,
                  Finance = f,
              }
            : from s in shipments
              join f in finances on s.Id equals f.ShipmentId into finance
              from f in finance.DefaultIfEmpty()
              select new Source
              {
                  Id = s.Id,
                  Shipment = s,
                  HouseOrdinal = null,
                  ClientId = s.ClientId,
                  CertificateNumber = s.CertificateNumber,
                  EtaDate = s.OceanImportDetails!.EtaDate,
                  AtaDate = s.OceanImportDetails.AtaDate,
                  Mbl = s.OceanImportDetails.Mbl,
                  ShippingLine = s.OceanImportDetails.ShippingLine,
                  CurrentStage = s.Houses.Where(h => h.Ordinal == 1).Select(h => h.CurrentStage).FirstOrDefault(),
                  Finance = f,
              };
    }

    private IQueryable<Source> ForTab(CustomsFinanceKind kind, CustomsFinanceTab tab, DateOnly today)
    {
        var query = ActiveRows(kind);
        if (tab == CustomsFinanceTab.Forecast)
            query = query.Where(x => x.Shipment.Status == CustomsShipmentStatus.Open);

        // Approved / Excluded are the same for both kinds.
        switch (tab)
        {
            case CustomsFinanceTab.Approved:
                return query.Where(x =>
                    x.Finance != null && x.Finance.Status == CustomsFinanceStatus.Approved);
            case CustomsFinanceTab.Excluded:
                return query.Where(x =>
                    x.Finance != null &&
                    x.Finance.Status == CustomsFinanceStatus.Deferred && x.Finance.DeferredUntilDate > today);
        }

        if (kind == CustomsFinanceKind.Release)
        {
            // 15-day window starting on ATA (inclusive): AtaDate <= today <= AtaDate + 15.
            // Qualifies by a release stage, or without any stage: Blue / Green track from the day after ATA,
            // Yellow track once 48 hours (2 Cairo days) have passed since ATA.
            // Requests confirmed into History (Disbursed, Screen 3 -> 4) leave the Forecast.
            var windowStart = today.AddDays(-CustomsFinanceWindow.ForecastDays);
            var yesterday = today.AddDays(-1);
            var twoDaysAgo = today.AddDays(-2);
            const string blue = OceanImportTrack.Blue;
            const string green = OceanImportTrack.Green;
            const string yellow = OceanImportTrack.Yellow;

            return tab switch
            {
                CustomsFinanceTab.Forecast => query.Where(x =>
                    (x.Finance == null || x.Finance.Status != CustomsFinanceStatus.Disbursed) &&
                    x.AtaDate != null && x.AtaDate >= windowStart &&
                    ((x.AtaDate <= today && x.CurrentStage != null && ReleaseStages.Contains(x.CurrentStage.Trim())) ||
                     (x.AtaDate <= yesterday && (x.Track == blue || x.Track == green)) ||
                     (x.AtaDate <= twoDaysAgo && x.Track == yellow))),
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
        var overdueFrom = CustomsFinanceWindow.ArrivalOverdueFrom;

        return tab switch
        {
            // Requests confirmed into History (Disbursed, Screen 3 -> 4) leave the Forecast; Approved ones (Screen 2) stay.
            CustomsFinanceTab.Forecast => query.Where(x =>
                (x.Finance == null || x.Finance.Status != CustomsFinanceStatus.Disbursed) &&
                x.EtaDate >= today && x.EtaDate <= forecastEnd),
            CustomsFinanceTab.Request => query.Where(x =>
                // Draft (amounts saved from Forecast) counts as "no decision yet": it joins the list when ETA is tomorrow
                // and stays (overdue) until it is approved or excluded.
                ((x.Finance == null || x.Finance.Status == CustomsFinanceStatus.Draft) &&
                 (x.EtaDate == tomorrow || (x.EtaDate <= today && x.EtaDate >= overdueFrom))) ||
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
        DateTime? approvedFromUtc,
        DateTime? approvedToUtcExclusive,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = dbContext.CustomsFinanceApprovalBatches.AsNoTracking().Where(b => b.Kind == kind);

        // Approval date range (Cairo days, converted to a UTC [from, to) range by the handler).
        if (approvedFromUtc is { } fromUtc)
            query = query.Where(b => b.ApprovedAtUtc >= fromUtc);
        if (approvedToUtcExclusive is { } toUtc)
            query = query.Where(b => b.ApprovedAtUtc < toUtc);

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
