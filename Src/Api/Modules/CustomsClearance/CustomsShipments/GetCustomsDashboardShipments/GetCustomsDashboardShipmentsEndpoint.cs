using System.Text.Json;
using CustomsClearance.Application.CustomsShipments.GetCustomsDashboardShipments;
using CustomsClearance.Application.CustomsShipments.Houses;
using CustomsClearance.Domain.Enums;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Api.Modules.CustomsClearance.CustomsShipments.GetCustomsDashboardShipments;

// Unpaged Open + Closed shipments for the Customs dashboard (same shipment JSON as the list endpoint, without alerts).
// Data Entry and the archives stay server-side paged.
// Requires customsclearance.dashboard.view (Super Admin only for now) and is limited to the caller's report scopes.
public static class GetCustomsDashboardShipmentsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/dashboard/shipments",
            async (
                ISender sender,
                IOptions<HttpJsonOptions> jsonOptions,
                HttpContext http,
                CancellationToken ct,
                ReportType? reportType = null) =>
            {
                if (reportType is { } rt &&
                    await CustomsReportAccess.ForbidIfReportNotAllowedAsync(http, rt) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new GetCustomsDashboardShipmentsQuery(reportType), ct);

                if (!result.IsSuccess)
                    return Results.BadRequest(result.Error);

                var allowed = await CustomsReportAccess.GetAllowedAsync(http);

                var options = jsonOptions.Value.SerializerOptions;

                return Results.Ok(result.Value
                    .Where(x => allowed.Contains(x.ReportType))
                    .Select(x => JsonSerializer.SerializeToNode(x, options)!.AsObject()
                        .AddBreakdown(OceanImportBreakdownDto.From(x), options))
                    .ToList());
            })
            .RequirePermission(PermissionCatalog.CustomsShipmentsView)
            .RequirePermission(PermissionCatalog.CustomsDashboardView);
    }
}
