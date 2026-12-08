using CustomsClearance.Application.CustomsShipments.AddCustomsUpdate;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.AddCustomsUpdate;

public static class AddCustomsUpdateEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/updates",
            async (
                Guid id,
                AddCustomsUpdateRequest request,
                ISender sender,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var command = new AddCustomsUpdateCommand(
                    id,
                    request.UpdateText,
                    request.HouseId);

                var result = await sender.Send(command, ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsEdit);
    }
}

public sealed record AddCustomsUpdateRequest(
    string UpdateText,
    Guid? HouseId = null);
