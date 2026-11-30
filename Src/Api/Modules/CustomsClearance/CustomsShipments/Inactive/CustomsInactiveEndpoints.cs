using CustomsClearance.Application.CustomsShipments.Inactive;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Domain.Enums;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.Inactive;

// Soft delete (Inactive archive) and the lightweight counts for tab badges.
// The paged Inactive listing is GET /api/customs-clearance/shipments?isDeleted=true.
public static class CustomsInactiveEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        // Moves an Open or Closed shipment to the read-only Inactive archive. No reactivate endpoint.
        app.MapDelete(
            "/api/customs-clearance/shipments/{id:guid}",
            async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new DeactivateCustomsShipmentCommand(id), ct);

                return result.IsSuccess
                    ? Results.Ok(new { success = true })
                    : CustomsShipmentLocks.TryGetLocker(result.Error, out var lockedByName)
                        ? Results.Conflict(new { error = result.Error, lockedByName })
                        : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsDelete);

        // { open, closed, inactive } x { oceanImport, oceanExport, domestic, total } from one grouped query.
        app.MapGet(
            "/api/customs-clearance/counts",
            async (ISender sender, HttpContext http, CancellationToken ct) =>
            {
                // Report executives: Closed counts only their own shipments (Open / Inactive stay department-wide).
                var result = await sender.Send(
                    new GetCustomsShipmentCountsQuery(await CustomsReportAccess.GetClosedCreatorFilterAsync(http, ct)),
                    ct);

                if (!result.IsSuccess)
                    return Results.BadRequest(result.Error);

                // Reports outside the caller's scope count as 0 (totals follow).
                var allowed = await CustomsReportAccess.GetAllowedAsync(http);

                CustomsCountsByReport Scope(CustomsCountsByReport c)
                {
                    var oi = allowed.Contains(ReportType.OceanImport) ? c.OceanImport : 0;
                    var oe = allowed.Contains(ReportType.OceanExport) ? c.OceanExport : 0;
                    var d = allowed.Contains(ReportType.Domestic) ? c.Domestic : 0;
                    return new CustomsCountsByReport(oi, oe, d, oi + oe + d);
                }

                var counts = result.Value;
                return Results.Ok(new CustomsShipmentCounts(
                    Scope(counts.Open),
                    Scope(counts.Closed),
                    Scope(counts.Inactive)));
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);

        // Distinct "Inactive by" names for the archive filter (max 200).
        app.MapGet(
            "/api/customs-clearance/shipments/inactive-by",
            async (ISender sender, HttpContext http, CancellationToken ct, ReportType? reportType = null) =>
            {
                if (reportType is { } rt &&
                    await CustomsReportAccess.ForbidIfReportNotAllowedAsync(http, rt) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(
                    new GetCustomsInactiveByNamesQuery(reportType, await CustomsReportAccess.GetReportFilterAsync(http)),
                    ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);
    }
}
