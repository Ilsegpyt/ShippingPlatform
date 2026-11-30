using CustomsClearance.Application.CustomsShipments.CloseCustomsShipment;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.CloseCustomsShipment;

public static class CloseCustomsShipmentEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/close",
            async (
                Guid id,
                ISender sender,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(
                    new CloseCustomsShipmentCommand(id),
                    ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : CustomsShipmentLocks.TryGetLocker(result.Error, out var lockedByName)
                        ? Results.Conflict(new { error = result.Error, lockedByName })
                        : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsClose);
    }
}
