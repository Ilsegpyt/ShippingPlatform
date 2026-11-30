using CustomsClearance.Application.CustomsShipments.GetCustomsShipmentById;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.GetCustomsShipmentById;

public static class GetCustomsShipmentByIdEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/shipments/{id:guid}",
            async (
                Guid id,
                ISender sender,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                if (await CustomsReportAccess.ForbidIfClosedNotOwnedAsync(http, sender, id, ct) is { } notOwned)
                    return notOwned;

                var result = await sender.Send(
                    new GetCustomsShipmentByIdQuery(id),
                    ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.NotFound(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);
    }
}
