using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Operations.Domain.Common;
using Operations.Domain.Entities.Fcl;
using Operations.Domain.Enums;

namespace Operations.Infrastructure.Persistence.Repositories;

// Multi-rule filter (AND / OR / NOT) and server-side sorting for the FCL operations list.
// Same pattern as FtlOperationRepository.BuildRulesPredicate. Keys are the FCL column keys of the frontend
// (OceanTransport/constants.js COLS), compared case-insensitively. Lookup columns take the id sent by the
// rule dropdown (GET /api/operations/fcl/filter-options) and still accept a typed name.
internal static class FclOperationQueryRules
{
    public static Expression<Func<Operation, bool>>? BuildRulesPredicate(string? rulesJson)
    {
        if (string.IsNullOrWhiteSpace(rulesJson)) return null;

        List<FclSearchRuleItem>? rules;
        try
        {
            rules = JsonSerializer.Deserialize<List<FclSearchRuleItem>>(rulesJson);
        }
        catch (JsonException)
        {
            return null;
        }

        var activeRules = rules?.Where(r => !string.IsNullOrWhiteSpace(r.V)).ToList();
        if (activeRules is null || activeRules.Count == 0) return null;

        var param = Expression.Parameter(typeof(Operation), "x");
        Expression? combined = null;

        foreach (var rule in activeRules)
        {
            var pred = BuildSingleRulePredicate(rule.K ?? "", rule.V!.Trim());
            if (pred is null) continue;

            var body = ParameterReplacer.Replace(pred.Body, pred.Parameters[0], param);
            if (combined is null)
            {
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

        return combined is null ? null : Expression.Lambda<Func<Operation, bool>>(combined, param);
    }

    private static Expression<Func<Operation, bool>>? BuildSingleRulePredicate(string key, string term)
    {
        var isId = Guid.TryParse(term, out var id);
        var idTerm = IdentifierNormalizer.Normalize(term) ?? term;
        var hasRawTerm = !string.Equals(idTerm, term, StringComparison.Ordinal);

        switch (key.Trim().ToLowerInvariant())
        {
            // ----- operation -----
            case "shipno":
                return x => x.ShipmentNumber != null && (EF.Functions.Like(x.ShipmentNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ShipmentNumber, $"%{term}%")));
            case "cert":
                return x => x.CertificateNumber != null && (EF.Functions.Like(x.CertificateNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.CertificateNumber, $"%{term}%")));
            case "vol":
                return int.TryParse(term, out var vol) ? x => x.NumberOfContainers == vol : x => false;
            case "oper":
                return x => x.CreatedByName != null && EF.Functions.Like(x.CreatedByName, $"%{term}%");
            case "status":
                return Enum.TryParse<OperationStatus>(term, true, out var status) ? x => x.Status == status : x => false;
            case "client":
                return isId ? x => x.ClientId == id : x => false; // names live in the Customers module: dropdown ids only
            case "line":
                return isId
                    ? x => x.ShippingLineId == id
                    : x => EF.Functions.Like(x.ShippingLine.Name, $"%{term}%") ||
                           (x.ShippingLine.Abbreviation != null && EF.Functions.Like(x.ShippingLine.Abbreviation, $"%{term}%"));
            case "invrcv":
                if (!TryParseDate(term, out var inv)) return null;
                var invStart = inv.ToDateTime(TimeOnly.MinValue);
                var invEnd = invStart.AddDays(1);
                return x => x.InvoicesReceivedDate >= invStart && x.InvoicesReceivedDate < invEnd;

            // ----- import / export details -----
            case "bl":
                return x =>
                    (x.ImportDetails != null && (EF.Functions.Like(x.ImportDetails.MBLNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ImportDetails.MBLNumber, $"%{term}%")))) ||
                    (x.ExportDetails != null && (EF.Functions.Like(x.ExportDetails.BookingNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ExportDetails.BookingNumber, $"%{term}%"))));
            case "booking":
                return x => x.ExportDetails != null && (EF.Functions.Like(x.ExportDetails.BookingNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ExportDetails.BookingNumber, $"%{term}%")));
            case "pod":
                return isId
                    ? x => (x.ImportDetails != null && x.ImportDetails.PODId == id) ||
                           (x.ExportDetails != null && x.ExportDetails.PODId == id)
                    : x => (x.ImportDetails != null && EF.Functions.Like(x.ImportDetails.POD.Name, $"%{term}%")) ||
                           (x.ExportDetails != null && x.ExportDetails.POD != null && EF.Functions.Like(x.ExportDetails.POD.Name, $"%{term}%"));
            case "pol":
                return isId
                    ? x => x.ExportDetails != null && x.ExportDetails.POLId == id
                    : x => x.ExportDetails != null && EF.Functions.Like(x.ExportDetails.POL.Name, $"%{term}%");
            case "pow":
                return isId
                    ? x => x.ExportDetails != null && x.ExportDetails.POWId == id
                    : x => x.ExportDetails != null && x.ExportDetails.POW != null && EF.Functions.Like(x.ExportDetails.POW.Name, $"%{term}%");
            case "terminal":
                return isId
                    ? x => (x.ImportDetails != null && x.ImportDetails.TerminalId == id) ||
                           (x.ExportDetails != null && x.ExportDetails.TerminalId == id)
                    : x => (x.ImportDetails != null && x.ImportDetails.Terminal != null && EF.Functions.Like(x.ImportDetails.Terminal.Name, $"%{term}%")) ||
                           (x.ExportDetails != null && x.ExportDetails.Terminal != null && EF.Functions.Like(x.ExportDetails.Terminal.Name, $"%{term}%"));
            case "clrtype":
                return Enum.TryParse<ClearanceType>(term, true, out var clr)
                    ? x => x.ExportDetails != null && x.ExportDetails.ClearanceType == clr
                    : x => false;
            case "customs":
                return x => x.ExportDetails != null && x.ExportDetails.Customs != null && EF.Functions.Like(x.ExportDetails.Customs, $"%{term}%");
            case "cut":
                return TryParseDate(term, out var cut) ? x => x.ExportDetails != null && x.ExportDetails.CutOffDate == cut : null;
            case "reqdate":
                return TryParseDate(term, out var req)
                    ? x => (x.ImportDetails != null && x.ImportDetails.RequiredOffloadingDate == req) ||
                           x.Containers.Any(c => c.RequiredLoadingDate == req)
                    : null;
            case "reqtime":
                return TryParseTime(term, out var reqT)
                    ? x => (x.ImportDetails != null && x.ImportDetails.RequiredOffloadingTime.Hour == reqT.Hour && x.ImportDetails.RequiredOffloadingTime.Minute == reqT.Minute) ||
                           x.Containers.Any(c => c.RequiredLoadingTime.HasValue && c.RequiredLoadingTime.Value.Hour == reqT.Hour && c.RequiredLoadingTime.Value.Minute == reqT.Minute)
                    : null;

            // ----- containers -----
            case "cntr":
                return x => x.Containers.Any(c => c.ContainerNumber != null && EF.Functions.Like(c.ContainerNumber, $"%{term}%"));
            case "size":
                return Enum.TryParse<ContainerType>(term, true, out var size)
                    ? x => x.Containers.Any(c => c.ContainerType == size)
                    : x => false;
            case "dest":
                return x => x.Containers.Any(c => c.Destination != null && EF.Functions.Like(c.Destination, $"%{term}%"));
            case "trucker":
                return isId
                    ? x => x.Containers.Any(c => c.TransporterId == id)
                    : x => x.Containers.Any(c => c.Transporter != null && EF.Functions.Like(c.Transporter.Name, $"%{term}%"));
            case "car":
                return x => x.Containers.Any(c => c.Vehicle != null && c.Vehicle.CarNumber != null && EF.Functions.Like(c.Vehicle.CarNumber, $"%{term}%"));
            case "driver":
                return x => x.Containers.Any(c =>
                    (c.DriverName != null && EF.Functions.Like(c.DriverName, $"%{term}%")) ||
                    (c.Driver != null && EF.Functions.Like(c.Driver.Name, $"%{term}%")));
            case "mob":
                return x => x.Containers.Any(c =>
                    (c.DriverMobile != null && EF.Functions.Like(c.DriverMobile, $"%{term}%")) ||
                    (c.Driver != null && c.Driver.MobileNumber != null && EF.Functions.Like(c.Driver.MobileNumber, $"%{term}%")));
            case "missdoc":
                return x => x.Containers.Any(c => c.MissingDocs != null && EF.Functions.Like(c.MissingDocs, $"%{term}%"));
            case "updates":
                return x => x.Containers.Any(c => c.Updates.Any(u => EF.Functions.Like(u.Details, $"%{term}%")));
            case "free":
                return TryParseDate(term, out var free) ? x => x.Containers.Any(c => c.FreeTimeTill == free) : null;
            case "arrdate":
                return TryParseDate(term, out var arr) ? x => x.Containers.Any(c => c.ActualArrivalDate == arr) : null;
            case "gateout":
                return TryParseDate(term, out var go) ? x => x.Containers.Any(c => c.GateOutDate == go) : null;
            case "missrcv":
                return TryParseDate(term, out var miss) ? x => x.Containers.Any(c => c.MissingDocsReceivedDate == miss) : null;
            case "checkout":
                if (!TryParseDate(term, out var chk)) return null;
                var chkStart = chk.ToDateTime(TimeOnly.MinValue);
                var chkEnd = chkStart.AddDays(1);
                return x => x.Containers.Any(c => c.CheckOutFromThePort >= chkStart && c.CheckOutFromThePort < chkEnd);
            case "arrtime":
                return TryParseTime(term, out var arrT)
                    ? x => x.Containers.Any(c => c.ActualArrivalTime.HasValue && c.ActualArrivalTime.Value.Hour == arrT.Hour && c.ActualArrivalTime.Value.Minute == arrT.Minute)
                    : null;
            case "gateoutt":
                return TryParseTime(term, out var goT)
                    ? x => x.Containers.Any(c => c.GateOutTime.HasValue && c.GateOutTime.Value.Hour == goT.Hour && c.GateOutTime.Value.Minute == goT.Minute)
                    : null;

            default:
                return null;
        }
    }

    /* ---------- sorting ---------- */

    // sortBy empty or unknown: newest first (Inactive archive: newest deactivated first). Ties: newest created first.
    public static IQueryable<Operation> ApplySort(IQueryable<Operation> query, string? sortBy, string? sortDirection, bool isDeleted)
    {
        var asc = string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<Operation>? ordered = (sortBy ?? "").Trim().ToLowerInvariant() switch
        {
            "shipno" => Sort(query, x => x.ShipmentNumber, asc),
            "cert" => Sort(query, x => x.CertificateNumber, asc),
            "vol" => Sort(query, x => x.NumberOfContainers, asc),
            "oper" => Sort(query, x => x.CreatedByName, asc),
            "status" => Sort(query, x => x.Status, asc),
            "line" => Sort(query, x => x.ShippingLine.Name, asc),
            "invrcv" => Sort(query, x => x.InvoicesReceivedDate, asc),
            "createdat" or "opentered" => Sort(query, x => x.CreatedAtUtc, asc),
            "deliveredat" => Sort(query, x => x.DeliveredAtUtc ?? x.CreatedAtUtc, asc),
            "deletedat" => Sort(query, x => x.DeletedAtUtc ?? x.CreatedAtUtc, asc),

            "bl" => Sort(query, x => x.ImportDetails != null ? x.ImportDetails.MBLNumber : x.ExportDetails!.BookingNumber, asc),
            "booking" => Sort(query, x => x.ExportDetails!.BookingNumber, asc),
            "pod" => Sort(query, x => x.ImportDetails != null ? x.ImportDetails.POD.Name : x.ExportDetails!.POD!.Name, asc),
            "pol" => Sort(query, x => x.ExportDetails!.POL.Name, asc),
            "pow" => Sort(query, x => x.ExportDetails!.POW!.Name, asc),
            "terminal" => Sort(query, x => x.ImportDetails != null ? x.ImportDetails.Terminal!.Name : x.ExportDetails!.Terminal!.Name, asc),
            "clrtype" => Sort(query, x => (ClearanceType?)x.ExportDetails!.ClearanceType, asc),
            "customs" => Sort(query, x => x.ExportDetails!.Customs, asc),
            "cut" => Sort(query, x => x.ExportDetails!.CutOffDate, asc),
            "reqdate" => Sort(query, x => x.ImportDetails != null
                ? (DateOnly?)x.ImportDetails.RequiredOffloadingDate
                : x.Containers.OrderBy(c => c.Ordinal).Select(c => c.RequiredLoadingDate).FirstOrDefault(), asc),
            "reqtime" => Sort(query, x => x.ImportDetails != null
                ? (TimeOnly?)x.ImportDetails.RequiredOffloadingTime
                : x.Containers.OrderBy(c => c.Ordinal).Select(c => c.RequiredLoadingTime).FirstOrDefault(), asc),

            // Container columns: the first container (by ordinal) decides.
            "cntr" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.ContainerNumber).FirstOrDefault(), asc),
            "size" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.ContainerType).FirstOrDefault(), asc),
            "dest" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.Destination).FirstOrDefault(), asc),
            "trucker" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.Transporter!.Name).FirstOrDefault(), asc),
            "car" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.Vehicle!.CarNumber).FirstOrDefault(), asc),
            "driver" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.DriverName ?? c.Driver!.Name).FirstOrDefault(), asc),
            "mob" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.DriverMobile ?? c.Driver!.MobileNumber).FirstOrDefault(), asc),
            "missdoc" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.MissingDocs).FirstOrDefault(), asc),
            "free" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.FreeTimeTill).FirstOrDefault(), asc),
            "arrdate" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.ActualArrivalDate).FirstOrDefault(), asc),
            "arrtime" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.ActualArrivalTime).FirstOrDefault(), asc),
            "gateout" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.GateOutDate).FirstOrDefault(), asc),
            "gateoutt" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.GateOutTime).FirstOrDefault(), asc),
            "missrcv" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.MissingDocsReceivedDate).FirstOrDefault(), asc),
            "checkout" => Sort(query, x => x.Containers.OrderBy(c => c.Ordinal).Select(c => c.CheckOutFromThePort).FirstOrDefault(), asc),

            _ => null, // client (names live in the Customers module) and unknown keys use the default order
        };

        if (ordered is null)
        {
            return isDeleted
                ? query.OrderByDescending(x => x.DeletedAtUtc ?? x.CreatedAtUtc).ThenByDescending(x => x.Id)
                : query.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id);
        }

        return ordered.ThenByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id);
    }

    // Blank values last in both directions, then the key itself.
    private static IOrderedQueryable<Operation> Sort<TKey>(IQueryable<Operation> query, Expression<Func<Operation, TKey>> key, bool asc)
    {
        var blankLast = BlankFlag(key);
        if (blankLast is null)
            return asc ? query.OrderBy(key) : query.OrderByDescending(key);

        var withBlanks = query.OrderBy(blankLast);
        return asc ? withBlanks.ThenBy(key) : withBlanks.ThenByDescending(key);
    }

    private static Expression<Func<Operation, int>>? BlankFlag<TKey>(Expression<Func<Operation, TKey>> key)
    {
        var type = typeof(TKey);
        if (type.IsValueType && Nullable.GetUnderlyingType(type) is null) return null;

        Expression blank = Expression.Equal(key.Body, Expression.Constant(null, type));
        if (type == typeof(string))
            blank = Expression.OrElse(blank, Expression.Equal(key.Body, Expression.Constant("", typeof(string))));

        var flag = Expression.Condition(blank, Expression.Constant(1), Expression.Constant(0));
        return Expression.Lambda<Func<Operation, int>>(flag, key.Parameters);
    }

    /* ---------- helpers ---------- */

    private static bool TryParseDate(string input, out DateOnly date)
    {
        string[] formats = ["yyyy-MM-dd", "dd-MMM-yyyy", "d-MMM-yyyy", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy"];
        var s = input.Trim();
        if (s.Length > 10 && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            date = DateOnly.FromDateTime(dt);
            return true;
        }

        return DateOnly.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool TryParseTime(string input, out TimeOnly time)
    {
        var s = input.Trim().ToLowerInvariant();
        if (int.TryParse(s, out var hour) && hour is >= 0 and <= 23)
        {
            time = new TimeOnly(hour, 0);
            return true;
        }

        string[] formats = ["H:mm", "HH:mm", "h:mmtt", "h:mm tt", "htt", "h tt"];
        return TimeOnly.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out time) ||
               TimeOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    private sealed class FclSearchRuleItem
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
