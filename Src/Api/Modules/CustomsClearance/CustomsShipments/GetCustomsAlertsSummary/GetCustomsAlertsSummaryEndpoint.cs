using CustomsClearance.Application.CustomsShipments.Alerts;
using CustomsClearance.Domain.Enums;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.GetCustomsAlertsSummary;

public static class GetCustomsAlertsSummaryEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/alerts/summary",
            async (ISender sender, HttpContext http, TimeProvider clock, CancellationToken ct) =>
            {
                // Alerts are Ocean Import only: callers without that scope get zero counts.
                if (!await CustomsReportAccess.CanAccessAsync(http, ReportType.OceanImport))
                    return Results.Ok(new CustomsAlertsSummary(CustomsAlerts.CairoToday(clock), 0, 0, 0, 0, 0, 0));

                var result = await sender.Send(new GetCustomsAlertsSummaryQuery(), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);
    }
}
