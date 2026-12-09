using CustomsClearance.Application.CustomsShipments.Supplementary;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.Supplementary;

// Supplementary Data page (Ocean Import, Open and Closed).
// Super Admin ONLY for now (on top of the existing shipment view / edit permissions). Its own permission keys
// come later; until then every endpoint here also checks ForbidIfNotSuperAdminAsync.
public static class OceanImportSupplementaryEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/shipments/{id:guid}/supplementary",
            async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await ForbidAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new GetOceanImportSupplementaryQuery(id), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.NotFound(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);

        app.MapPut(
            "/api/customs-clearance/shipments/{id:guid}/supplementary",
            async (
                Guid id,
                UpdateOceanImportSupplementaryCommand request,
                ISender sender,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await ForbidAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(request with { ShipmentId = id }, ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsEdit);

        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/supplementary/docs-updates",
            async (
                Guid id,
                AddOceanImportDocsUpdateRequest request,
                ISender sender,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await ForbidAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(
                    new AddOceanImportDocsUpdateCommand(id, request.HouseId, request.UpdateText),
                    ct);

                return result.IsSuccess
                    ? Results.Ok()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsEdit);
    }

    // Super Admin only for now, plus the same access as the shipment itself: report scope,
    // and executives only reach the Closed shipments they created.
    private static async Task<IResult?> ForbidAsync(HttpContext http, ISender sender, Guid id, CancellationToken ct) =>
        await CustomsReportAccess.ForbidIfNotSuperAdminAsync(http, ct)
        ?? await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct)
        ?? await CustomsReportAccess.ForbidIfClosedNotOwnedAsync(http, sender, id, ct);
}

public sealed record AddOceanImportDocsUpdateRequest(
    Guid HouseId,
    string UpdateText);
