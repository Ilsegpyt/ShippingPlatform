using CustomsClearance.Application.CustomsShipments.GetCustomsDashboardShipments;
using CustomsClearance.Domain.Enums;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.GetCustomsDashboardShipments;

// Unpaged Open + Closed shipments for the Customs dashboard (same shipment JSON as the list endpoint, without alerts).
// Data Entry and the archives stay server-side paged.
public static class GetCustomsDashboardShipmentsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/dashboard/shipments",
            async (ISender sender, CancellationToken ct, ReportType? reportType = null) =>
            {
                var result = await sender.Send(new GetCustomsDashboardShipmentsQuery(reportType), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);
    }
}
