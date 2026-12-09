using CustomsClearance.Application.CustomsShipments.CostStatus;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.CostStatus;

// COST STATUS of closed Ocean Import shipments: SENT, then RECEIVED (the same user may do both).
public static class CustomsCostStatusEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/cost-sent",
            async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new MarkCustomsCostSentCommand(id), ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsCostStatusSent);

        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/cost-received",
            async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new MarkCustomsCostReceivedCommand(id), ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsCostStatusReceived);
    }
}
