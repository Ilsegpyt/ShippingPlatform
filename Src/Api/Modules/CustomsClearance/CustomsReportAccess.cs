using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.CustomsShipments.ReportAccess;
using CustomsClearance.Domain.Enums;
using Identity.Contracts;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Api.Modules.CustomsClearance;

// Report-scope authorization for Customs Clearance, on top of the action permission each endpoint requires:
// a caller may only read or change shipments of the reports whose scope permission they hold
// (customsclearance.oceanimport.view | oceanexport.view | domestic.view).
// Checks go through PermissionAuthorizationHandler, so Super Admin passes every scope.
public static class CustomsReportAccess
{
    private const string AllowedItemKey = "customs.allowedReportTypes";

    public static readonly IReadOnlyList<ReportType> AllReportTypes =
        [ReportType.OceanImport, ReportType.OceanExport, ReportType.Domestic];

    public static PermissionKey ScopePermission(ReportType reportType) => reportType switch
    {
        ReportType.OceanImport => PermissionCatalog.CustomsOceanImportView,
        ReportType.OceanExport => PermissionCatalog.CustomsOceanExportView,
        ReportType.Domestic => PermissionCatalog.CustomsDomesticView,
        _ => throw new ArgumentOutOfRangeException(nameof(reportType), reportType, null)
    };

    public static async Task<bool> HasPermissionAsync(HttpContext http, PermissionKey permission)
    {
        var authorization = http.RequestServices.GetRequiredService<IAuthorizationService>();
        var result = await authorization.AuthorizeAsync(
            http.User,
            null,
            [new PermissionRequirement(permission)]);

        return result.Succeeded;
    }

    // Reports the caller may access, cached for the request.
    public static async Task<IReadOnlyList<ReportType>> GetAllowedAsync(HttpContext http)
    {
        if (http.Items.TryGetValue(AllowedItemKey, out var cached) && cached is IReadOnlyList<ReportType> list)
            return list;

        var allowed = new List<ReportType>();

        foreach (var reportType in AllReportTypes)
        {
            if (await HasPermissionAsync(http, ScopePermission(reportType)))
                allowed.Add(reportType);
        }

        http.Items[AllowedItemKey] = allowed;
        return allowed;
    }

    public static async Task<bool> CanAccessAsync(HttpContext http, ReportType reportType) =>
        (await GetAllowedAsync(http)).Contains(reportType);

    // Filter for "all reports" queries: null when every report is allowed (no extra filter needed),
    // otherwise the allowed subset (possibly empty).
    public static async Task<IReadOnlyCollection<ReportType>?> GetReportFilterAsync(HttpContext http)
    {
        var allowed = await GetAllowedAsync(http);
        return allowed.Count == AllReportTypes.Count ? null : allowed;
    }

    // 403 when the shipment belongs to a report the caller may not access. Returns null to continue:
    // the shipment is allowed, or it does not exist (the endpoint then returns its usual not-found error).
    public static async Task<IResult?> ForbidIfShipmentNotAllowedAsync(
        HttpContext http,
        ISender sender,
        Guid shipmentId,
        CancellationToken ct)
    {
        var reportType = await sender.Send(new GetCustomsShipmentReportTypeQuery(shipmentId), ct);

        if (reportType is null)
            return null;

        return await CanAccessAsync(http, reportType.Value)
            ? null
            : Results.Forbid();
    }

    // ---------- Closed creator scope ----------
    // Roles listed here see only the Closed shipments they created. EMPTY since 2026-12-09 (user's decision):
    // the three report executives now see every Closed shipment of their own report, like everyone else.
    // Report scope (oceanimport / oceanexport / domestic) still applies. Add a role back here to re-enable it.
    private const string ClosedCreatorItemKey = "customs.closedCreatorFilter";

    public static readonly IReadOnlySet<string> CreatorScopedExecutiveRoles = new HashSet<string>(StringComparer.Ordinal);

    // The caller's user id when their role is creator-scoped (Closed limited to their own), otherwise null.
    // Cached for the request.
    public static async Task<string?> GetClosedCreatorFilterAsync(HttpContext http, CancellationToken ct)
    {
        if (CreatorScopedExecutiveRoles.Count == 0)
            return null;

        if (http.Items.TryGetValue(ClosedCreatorItemKey, out var cached))
            return cached as string;

        var currentUser = http.RequestServices.GetRequiredService<ICurrentUser>();
        string? creatorFilter = null;

        if (currentUser.UserId != Guid.Empty)
        {
            var userAccessQueries = http.RequestServices.GetRequiredService<IUserAccessQueries>();
            var access = await userAccessQueries.GetAccessInfoAsync(currentUser.UserId, ct);

            if (access is { TokenType: "internal", RoleName: { } roleName } &&
                CreatorScopedExecutiveRoles.Contains(roleName))
                creatorFilter = currentUser.UserId.ToString();
        }

        http.Items[ClosedCreatorItemKey] = creatorFilter;
        return creatorFilter;
    }

    // Creator filter for a list of one status: only Closed is scoped.
    public static async Task<string?> GetClosedCreatorFilterAsync(
        HttpContext http,
        CustomsShipmentStatus? status,
        CancellationToken ct) =>
        status == CustomsShipmentStatus.Closed
            ? await GetClosedCreatorFilterAsync(http, ct)
            : null;

    // 403 when the caller is a report executive and the shipment is an active Closed one they did not create
    // (old shipments without a creator included). Returns null to continue.
    public static async Task<IResult?> ForbidIfClosedNotOwnedAsync(
        HttpContext http,
        ISender sender,
        Guid shipmentId,
        CancellationToken ct)
    {
        var creatorFilter = await GetClosedCreatorFilterAsync(http, ct);

        if (creatorFilter is null)
            return null;

        var info = await sender.Send(new GetCustomsShipmentAccessInfoQuery(shipmentId), ct);

        return info is { IsDeleted: false, Status: CustomsShipmentStatus.Closed } &&
               info.CreatedByUserId != creatorFilter
            ? Results.Forbid()
            : null;
    }

    // 403 unless the caller is Super Admin (active internal user whose role is "Super Admin",
    // same rule as the permission handler). Returns null to continue.
    public static async Task<IResult?> ForbidIfNotSuperAdminAsync(HttpContext http, CancellationToken ct)
    {
        var currentUser = http.RequestServices.GetRequiredService<ICurrentUser>();

        if (currentUser.UserId == Guid.Empty)
            return Results.Forbid();

        var userAccessQueries = http.RequestServices.GetRequiredService<IUserAccessQueries>();
        var access = await userAccessQueries.GetAccessInfoAsync(currentUser.UserId, ct);

        return access is { IsActive: true, TokenType: "internal", RoleName: "Super Admin" }
            ? null
            : Results.Forbid();
    }

    // 403 when the caller may not access the given report.
    public static async Task<IResult?> ForbidIfReportNotAllowedAsync(HttpContext http, ReportType reportType) =>
        await CanAccessAsync(http, reportType)
            ? null
            : Results.Forbid();
}
