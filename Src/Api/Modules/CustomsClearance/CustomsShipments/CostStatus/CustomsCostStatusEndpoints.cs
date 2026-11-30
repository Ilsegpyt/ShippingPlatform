using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.CustomsShipments.CostStatus;
using Identity.Contracts;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.CostStatus;

// COST STATUS of closed Ocean Import shipments: SENT, then RECEIVED by a different user (Super Admin exempt).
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
            async (
                Guid id,
                ISender sender,
                ICurrentUser currentUser,
                IUserAccessQueries userAccessQueries,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                // Same Super Admin rule as the permission handler: active internal user whose role is "Super Admin".
                var access = currentUser.UserId == Guid.Empty
                    ? null
                    : await userAccessQueries.GetAccessInfoAsync(currentUser.UserId, ct);

                var isSuperAdmin =
                    access is { IsActive: true, TokenType: "internal", RoleName: "Super Admin" };

                var result = await sender.Send(new MarkCustomsCostReceivedCommand(id, isSuperAdmin), ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsCostStatusReceived);
    }
}
