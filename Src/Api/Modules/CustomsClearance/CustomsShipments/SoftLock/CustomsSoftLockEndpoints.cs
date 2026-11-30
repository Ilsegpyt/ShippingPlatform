using CustomsClearance.Application.CustomsShipments.SoftLock;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.SoftLock;

// Soft lock (concurrency control) for Open customs shipments, same contract as FCL /api/operations/{id}/lock|unlock|take-over.
public static class CustomsSoftLockEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        // Acquire or renew (heartbeat). 409 { error, lockedByName } while another user holds it.
        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/lock",
            async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new LockCustomsShipmentCommand(id), ct);

                if (result.IsSuccess)
                    return Results.Ok(result.Value);

                return CustomsShipmentLocks.TryGetLocker(result.Error, out var lockedByName)
                    ? Results.Conflict(new { error = result.Error, lockedByName })
                    : Results.BadRequest(new { error = result.Error });
            }).RequirePermission(PermissionCatalog.CustomsShipmentsEdit);

        // Release: own lock or an expired one; force = true releases any lock (also sent by the tab-close beacon with false).
        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/unlock",
            async (Guid id, UnlockCustomsShipmentRequest? request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new UnlockCustomsShipmentCommand(id, request?.Force ?? false), ct);

                return result.IsSuccess
                    ? Results.Ok(new { success = true })
                    : Results.BadRequest(new { error = result.Error });
            }).RequirePermission(PermissionCatalog.CustomsShipmentsEdit);

        // Seize another user's lock (managers: customsclearance.shipments.takeover).
        app.MapPost(
            "/api/customs-clearance/shipments/{id:guid}/take-over",
            async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(new TakeOverCustomsShipmentCommand(id), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(new { error = result.Error });
            }).RequirePermission(PermissionCatalog.CustomsShipmentsTakeOver);
    }
}

public sealed record UnlockCustomsShipmentRequest(bool Force = false);
