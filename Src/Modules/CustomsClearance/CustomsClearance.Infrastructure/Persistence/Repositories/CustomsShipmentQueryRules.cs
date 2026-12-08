using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

// Quick search, multi-rule filter (AND / OR / NOT) and server-side sorting for the Customs shipments list.
// Same pattern as FtlOperationRepository (BuildRulesPredicate + ParameterReplacer). Rule and sort keys are the
// camelCase field keys of the frontend (lib/core.js), compared case-insensitively.
// Ocean Import fields kept per house match when any house matches; sorting uses the first house.
internal static class CustomsShipmentQueryRules
{
    public static Expression<Func<CustomsShipment, bool>> QuickSearch(string term) =>
        x =>
            (x.ShipmentNumber != null && EF.Functions.Like(x.ShipmentNumber, $"%{term}%")) ||
            (x.CertificateNumber != null && EF.Functions.Like(x.CertificateNumber, $"%{term}%")) ||
            (x.LatestUpdate != null && EF.Functions.Like(x.LatestUpdate, $"%{term}%")) ||
            (x.OceanImportDetails != null && (
                EF.Functions.Like(x.OceanImportDetails.Mbl, $"%{term}%") ||
                x.Houses.Any(h =>
                    (h.AcidNumber != null && EF.Functions.Like(h.AcidNumber, $"%{term}%")) ||
                    (h.Hbl != null && EF.Functions.Like(h.Hbl, $"%{term}%")) ||
                    (h.CertificateNumber != null && EF.Functions.Like(h.CertificateNumber, $"%{term}%")) ||
                    (h.LatestUpdate != null && EF.Functions.Like(h.LatestUpdate, $"%{term}%"))))) ||
            (x.OceanExportDetails != null && (
                EF.Functions.Like(x.OceanExportDetails.BookingNumber, $"%{term}%") ||
                EF.Functions.Like(x.OceanExportDetails.CommercialInvoiceNumber, $"%{term}%"))) ||
            (x.DomesticImportDetails != null &&
                EF.Functions.Like(x.DomesticImportDetails.CommercialInvoiceNumber, $"%{term}%"));

    /* ---------- rules ---------- */

    public static Expression<Func<CustomsShipment, bool>>? BuildRulesPredicate(string? rulesJson)
    {
        if (string.IsNullOrWhiteSpace(rulesJson)) return null;

        List<CustomsSearchRuleItem>? rules;
        try
        {
            rules = JsonSerializer.Deserialize<List<CustomsSearchRuleItem>>(rulesJson);
        }
        catch (JsonException)
        {
            return null;
        }

        var activeRules = rules?.Where(r => !string.IsNullOrWhiteSpace(r.V)).ToList();
        if (activeRules is null || activeRules.Count == 0) return null;

        var param = Expression.Parameter(typeof(CustomsShipment), "x");
        Expression? combined = null;

        foreach (var rule in activeRules)
        {
            var pred = BuildSingleRulePredicate(rule.K ?? "__all", rule.V!.Trim());
            if (pred is null) continue;

            var body = ParameterReplacer.Replace(pred.Body, pred.Parameters[0], param);
            if (combined is null)
            {
                // The first rule has no join (a leading NOT still excludes, like the FTL rules).
                combined = string.Equals(rule.Join?.Trim(), "NOT", StringComparison.OrdinalIgnoreCase)
                    ? Expression.Not(body)
                    : body;
                continue;
            }

            combined = (rule.Join ?? "AND").Trim().ToUpperInvariant() switch
            {
                "OR" => Expression.OrElse(combined, body),
                "NOT" => Expression.AndAlso(combined, Expression.Not(body)),
                _ => Expression.AndAlso(combined, body)
            };
        }

        return combined is null ? null : Expression.Lambda<Func<CustomsShipment, bool>>(combined, param);
    }

    // Lookup / enum fields (dropdown values from filter-options) match exactly; free text matches "contains".
    private static Expression<Func<CustomsShipment, bool>>? BuildSingleRulePredicate(string key, string term)
    {
        switch (key.Trim().ToLowerInvariant())
        {
            case "__all":
                return QuickSearch(term);

            // ----- shipment (all reports) -----
            case "shipmentnumber":
                return x => x.ShipmentNumber != null && EF.Functions.Like(x.ShipmentNumber, $"%{term}%");
            case "certificatenumber":
                return x =>
                    (x.CertificateNumber != null && EF.Functions.Like(x.CertificateNumber, $"%{term}%")) ||
                    x.Houses.Any(h => h.CertificateNumber != null && EF.Functions.Like(h.CertificateNumber, $"%{term}%"));
            case "latestupdate":
                return x =>
                    (x.LatestUpdate != null && EF.Functions.Like(x.LatestUpdate, $"%{term}%")) ||
                    x.Houses.Any(h => h.LatestUpdate != null && EF.Functions.Like(h.LatestUpdate, $"%{term}%"));
            case "clientid":
                return Guid.TryParse(term, out var clientId)
                    ? x => x.ClientId == clientId || x.Houses.Any(h => h.ClientId == clientId)
                    : x => false;

            // ----- shared by several reports -----
            case "clearancetype":
                if (Enum.TryParse<CustomsClearanceType>(term, true, out var clearanceType))
                    return x =>
                        (x.OceanImportDetails != null && x.OceanImportDetails.ClearanceType == clearanceType) ||
                        (x.OceanExportDetails != null && x.OceanExportDetails.ClearanceType == clearanceType);
                return x => false;
            case "certificationtype":
                if (Enum.TryParse<OceanExportCertificationType>(term, true, out var certificationType))
                    return x => x.OceanExportDetails != null && x.OceanExportDetails.CertificationType == certificationType;
                return x => false;
            case "pod":
                return x =>
                    (x.OceanImportDetails != null && x.OceanImportDetails.Pod == term) ||
                    (x.OceanExportDetails != null && x.OceanExportDetails.Pod == term);
            case "containertype":
                return x =>
                    (x.OceanImportDetails != null && x.OceanImportDetails.ContainerType == term) ||
                    (x.OceanExportDetails != null && x.OceanExportDetails.ContainerType == term) ||
                    x.Containers.Any(c => c.ContainerType == term);
            case "numberofcontainers":
                return int.TryParse(term, out var containers)
                    ? x =>
                        (x.OceanImportDetails != null && x.OceanImportDetails.NumberOfContainers == containers) ||
                        (x.OceanExportDetails != null && x.OceanExportDetails.NumberOfContainers == containers)
                    : x => false;
            case "missingdocs":
                return x =>
                    x.Houses.Any(h => h.MissingDocs != null && EF.Functions.Like(h.MissingDocs, $"%{term}%")) ||
                    (x.DomesticImportDetails != null && x.DomesticImportDetails.MissingDocs != null && EF.Functions.Like(x.DomesticImportDetails.MissingDocs, $"%{term}%"));
            case "commercialinvoicenumber":
                return x =>
                    (x.OceanExportDetails != null && EF.Functions.Like(x.OceanExportDetails.CommercialInvoiceNumber, $"%{term}%")) ||
                    (x.DomesticImportDetails != null && EF.Functions.Like(x.DomesticImportDetails.CommercialInvoiceNumber, $"%{term}%"));

            // ----- Ocean Import -----
            case "shipmenttype":
                if (Enum.TryParse<OceanImportShipmentType>(term, true, out var shipmentType))
                    return x => x.OceanImportDetails != null && x.OceanImportDetails.ShipmentType == shipmentType;
                return x => false;
            case "factory":
                return x => x.Houses.Any(h => h.Factory != null && h.Factory.Name == term);
            case "storagefreetime":
                return int.TryParse(term, out var storageFreeTime)
                    ? x => x.OceanImportDetails != null && x.OceanImportDetails.StorageFreeTime == storageFreeTime
                    : x => false;
            case "track":
                return x => x.Houses.Any(h => h.Track == term);
            case "shippingline":
                return x => x.OceanImportDetails != null && x.OceanImportDetails.ShippingLine == term;
            case "terminal":
                return x => x.OceanImportDetails != null && x.OceanImportDetails.Terminal == term;
            case "currentstage":
                return x => x.Houses.Any(h => h.CurrentStage == term);
            case "customsdeclarations":
                return x => x.Houses.Any(h => h.CustomsDeclarations != null && EF.Functions.Like(h.CustomsDeclarations, $"%{term}%"));
            case "acidnumber":
                return x => x.Houses.Any(h => h.AcidNumber != null && EF.Functions.Like(h.AcidNumber, $"%{term}%"));
            case "mbl":
                return x => x.OceanImportDetails != null && EF.Functions.Like(x.OceanImportDetails.Mbl, $"%{term}%");
            case "hbl":
                return x => x.Houses.Any(h => h.Hbl != null && EF.Functions.Like(h.Hbl, $"%{term}%"));
            case "commodity":
                return x => x.Houses.Any(h => h.Commodity != null && EF.Functions.Like(h.Commodity, $"%{term}%"));
            case "freetime":
                return int.TryParse(term, out var freeTime)
                    ? x => x.OceanImportDetails != null && x.OceanImportDetails.FreeTime == freeTime
                    : x => false;
            case "etadate":
                return TryParseDate(term, out var eta) ? x => x.OceanImportDetails != null && x.OceanImportDetails.EtaDate == eta : null;
            case "atadate":
                return TryParseDate(term, out var ata) ? x => x.OceanImportDetails != null && x.OceanImportDetails.AtaDate == ata : null;
            case "dateoffreetimeend":
                return TryParseDate(term, out var fte) ? x => x.OceanImportDetails != null && x.OceanImportDetails.DateOfFreeTimeEnd == fte : null;
            case "dodate":
                return TryParseDate(term, out var doDate) ? x => x.OceanImportDetails != null && x.OceanImportDetails.DoDate == doDate : null;
            case "inspectiondate":
                return TryParseDate(term, out var insp) ? x => x.Houses.Any(h => h.InspectionDate == insp) : null;

            // ----- Ocean Export -----
            case "customsarea":
                return x => x.OceanExportDetails != null && x.OceanExportDetails.CustomsArea == term;
            case "pol":
                return x => x.OceanExportDetails != null && x.OceanExportDetails.Pol == term;
            case "bookingnumber":
                return x => x.OceanExportDetails != null && EF.Functions.Like(x.OceanExportDetails.BookingNumber, $"%{term}%");
            case "cutoff":
                if (!TryParseDate(term, out var cutoffDay)) return null;
                var dayStart = cutoffDay.ToDateTime(TimeOnly.MinValue);
                var dayEnd = dayStart.AddDays(1);
                return x => x.OceanExportDetails != null && x.OceanExportDetails.Cutoff >= dayStart && x.OceanExportDetails.Cutoff < dayEnd;
            case "loadingdate":
                return TryParseDate(term, out var loading) ? x => x.OceanExportDetails != null && x.OceanExportDetails.LoadingDate == loading : null;
            case "certificatedate":
                return TryParseDate(term, out var cert) ? x => x.OceanExportDetails != null && x.OceanExportDetails.CertificateDate == cert : null;
            case "dateofcoo":
                return TryParseDate(term, out var coo) ? x => x.OceanExportDetails != null && x.OceanExportDetails.DateOfCoo == coo : null;
            case "dateofreceivingform13":
                return TryParseDate(term, out var form13) ? x => x.OceanExportDetails != null && x.OceanExportDetails.DateOfReceivingForm13 == form13 : null;

            // ----- Domestic -----
            case "numberofpieces":
                return int.TryParse(term, out var pieces)
                    ? x => x.DomesticImportDetails != null && x.DomesticImportDetails.NumberOfPieces == pieces
                    : x => false;
            case "dateofreceivingmissingdocs":
                return TryParseDate(term, out var docs) ? x => x.DomesticImportDetails != null && x.DomesticImportDetails.DateOfReceivingMissingDocs == docs : null;

            default:
                return null;
        }
    }

    /* ---------- sorting ---------- */

    // sortBy empty or unknown: the default order (Open Ocean Import = ETA closest to today first, others = newest first).
    // Open Ocean Import sorted by ETA ascending uses the same closest-to-today order.
    // Blank values always go last; ties keep the newest shipment first. today = Cairo date (from the injected clock).
    public static IQueryable<CustomsShipment> ApplySort(
        IQueryable<CustomsShipment> query,
        ReportType reportType,
        CustomsShipmentStatus status,
        string? sortBy,
        string? sortDirection,
        DateOnly today)
    {
        var asc = !string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        var export = reportType == ReportType.OceanExport;
        var key = (sortBy ?? "").Trim().ToLowerInvariant();

        IOrderedQueryable<CustomsShipment>? ordered = key switch
        {
            "shipmentnumber" => Sort(query, x => x.ShipmentNumber, asc),
            "certificatenumber" => Sort(query, x => x.CertificateNumber, asc),
            "latestupdate" => Sort(query, x => x.LatestUpdate, asc),
            "status" => Sort(query, x => x.Status, asc),
            "createdatutc" => Sort(query, x => x.CreatedAtUtc, asc),

            "clearancetype" => export
                ? Sort(query, x => x.OceanExportDetails!.ClearanceType, asc)
                : Sort(query, x => x.OceanImportDetails!.ClearanceType, asc),
            "certificationtype" => Sort(query, x => x.OceanExportDetails!.CertificationType, asc),
            "pod" => export
                ? Sort(query, x => x.OceanExportDetails!.Pod, asc)
                : Sort(query, x => x.OceanImportDetails!.Pod, asc),
            "containertype" => export
                ? Sort(query, x => x.OceanExportDetails!.ContainerType, asc)
                : Sort(query, x => x.OceanImportDetails!.ContainerType, asc),
            "numberofcontainers" => export
                ? Sort(query, x => (int?)x.OceanExportDetails!.NumberOfContainers, asc)
                : Sort(query, x => x.OceanImportDetails!.NumberOfContainers, asc),
            "missingdocs" => reportType == ReportType.Domestic
                ? Sort(query, x => x.DomesticImportDetails!.MissingDocs, asc)
                : Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.MissingDocs).FirstOrDefault(), asc),
            "commercialinvoicenumber" => reportType == ReportType.Domestic
                ? Sort(query, x => x.DomesticImportDetails!.CommercialInvoiceNumber, asc)
                : Sort(query, x => x.OceanExportDetails!.CommercialInvoiceNumber, asc),

            "shipmenttype" => Sort(query, x => x.OceanImportDetails!.ShipmentType, asc),
            "factory" => Sort(
                query, x => x.Houses.OrderBy(h => h.Ordinal).Select(h => h.Factory!.Name).FirstOrDefault(), asc),
            "storagefreetime" => Sort(query, x => x.OceanImportDetails!.StorageFreeTime, asc),
            "track" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.Track).FirstOrDefault(), asc),
            "customsdeclarations" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.CustomsDeclarations).FirstOrDefault(), asc),
            "acidnumber" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.AcidNumber).FirstOrDefault(), asc),
            "mbl" => Sort(query, x => x.OceanImportDetails!.Mbl, asc),
            "hbl" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.Hbl).FirstOrDefault(), asc),
            "shippingline" => Sort(query, x => x.OceanImportDetails!.ShippingLine, asc),
            "commodity" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.Commodity).FirstOrDefault(), asc),
            "terminal" => Sort(query, x => x.OceanImportDetails!.Terminal, asc),
            "currentstage" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.CurrentStage).FirstOrDefault(), asc),
            "etadate" => Sort(query, x => (DateOnly?)x.OceanImportDetails!.EtaDate, asc),
            "atadate" => Sort(query, x => x.OceanImportDetails!.AtaDate, asc),
            "freetime" => Sort(query, x => x.OceanImportDetails!.FreeTime, asc),
            "dateoffreetimeend" => Sort(query, x => x.OceanImportDetails!.DateOfFreeTimeEnd, asc),
            "dodate" => Sort(query, x => x.OceanImportDetails!.DoDate, asc),
            "inspectiondate" => Sort(query, x => x.Houses.Where(h => h.Ordinal == 1).Select(h => h.InspectionDate).FirstOrDefault(), asc),

            "customsarea" => Sort(query, x => x.OceanExportDetails!.CustomsArea, asc),
            "pol" => Sort(query, x => x.OceanExportDetails!.Pol, asc),
            "bookingnumber" => Sort(query, x => x.OceanExportDetails!.BookingNumber, asc),
            "cutoff" => Sort(query, x => x.OceanExportDetails!.Cutoff, asc),
            "loadingdate" => Sort(query, x => x.OceanExportDetails!.LoadingDate, asc),
            "certificatedate" => Sort(query, x => x.OceanExportDetails!.CertificateDate, asc),
            "dateofcoo" => Sort(query, x => x.OceanExportDetails!.DateOfCoo, asc),
            "dateofreceivingform13" => Sort(query, x => x.OceanExportDetails!.DateOfReceivingForm13, asc),

            "numberofpieces" => Sort(query, x => (int?)x.DomesticImportDetails!.NumberOfPieces, asc),
            "dateofreceivingmissingdocs" => Sort(query, x => x.DomesticImportDetails!.DateOfReceivingMissingDocs, asc),

            _ => null, // clientId (names live in another module) and unknown keys use the default order
        };

        var openOceanImport = reportType == ReportType.OceanImport && status == CustomsShipmentStatus.Open;

        // Open Ocean Import, ETA ascending (the screen's default) or no sort: ETA closest to today first.
        if (openOceanImport && (ordered is null || (key == "etadate" && asc)))
            return EtaClosestToTodayFirst(query, today).ThenByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id);

        if (ordered is null)
            return query.OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id);

        return ordered.ThenByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id);
    }

    // From yesterday (Cairo) onward ascending (yesterday, today, tomorrow, ...),
    // then the older ETAs, the most recent of those first. Example, today = 6: 5, 6, 7, 8, 9, 4, 3.
    private static IOrderedQueryable<CustomsShipment> EtaClosestToTodayFirst(IQueryable<CustomsShipment> query, DateOnly today)
    {
        var yesterday = today.AddDays(-1);
        return query
            .OrderBy(x => x.OceanImportDetails!.EtaDate >= yesterday ? 0 : 1)
            .ThenBy(x => x.OceanImportDetails!.EtaDate >= yesterday ? (DateOnly?)x.OceanImportDetails.EtaDate : null)
            .ThenByDescending(x => x.OceanImportDetails!.EtaDate);
    }

    // Blank values last in both directions, then the key itself.
    private static IOrderedQueryable<CustomsShipment> Sort<TKey>(
        IQueryable<CustomsShipment> query,
        Expression<Func<CustomsShipment, TKey>> key,
        bool asc)
    {
        var blankLast = BlankFlag(key);
        var withBlanks = blankLast is null ? null : query.OrderBy(blankLast);

        if (withBlanks is null)
            return asc ? query.OrderBy(key) : query.OrderByDescending(key);

        return asc ? withBlanks.ThenBy(key) : withBlanks.ThenByDescending(key);
    }

    // x => (key == null [|| key == ""]) ? 1 : 0, or null when the key can never be blank.
    private static Expression<Func<CustomsShipment, int>>? BlankFlag<TKey>(Expression<Func<CustomsShipment, TKey>> key)
    {
        var type = typeof(TKey);
        if (type.IsValueType && Nullable.GetUnderlyingType(type) is null) return null;

        Expression blank = Expression.Equal(key.Body, Expression.Constant(null, type));
        if (type == typeof(string))
            blank = Expression.OrElse(blank, Expression.Equal(key.Body, Expression.Constant("", typeof(string))));

        var flag = Expression.Condition(blank, Expression.Constant(1), Expression.Constant(0));
        return Expression.Lambda<Func<CustomsShipment, int>>(flag, key.Parameters);
    }

    /* ---------- helpers ---------- */

    private static bool TryParseDate(string input, out DateOnly date)
    {
        string[] formats = ["yyyy-MM-dd", "dd-MMM-yyyy", "d-MMM-yyyy", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy"];
        var s = input.Trim();
        if (s.Length > 10 && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            date = DateOnly.FromDateTime(dt); // a datetime value ("2026-11-29T10:00") matches its day
            return true;
        }

        return DateOnly.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private sealed class CustomsSearchRuleItem
    {
        [JsonPropertyName("k")]
        public string? K { get; set; }

        [JsonPropertyName("v")]
        public string? V { get; set; }

        [JsonPropertyName("join")]
        public string? Join { get; set; }
    }

    private sealed class ParameterReplacer(ParameterExpression source, ParameterExpression target) : ExpressionVisitor
    {
        public static Expression Replace(Expression body, ParameterExpression source, ParameterExpression target)
            => new ParameterReplacer(source, target).Visit(body);

        protected override Expression VisitParameter(ParameterExpression node)
            => node == source ? target : base.VisitParameter(node);
    }
}
