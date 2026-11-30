using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Application.CustomsShipments.UpdateCustomsShipment;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.UpdateCustomsShipment;

public static class UpdateCustomsShipmentEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/customs-clearance/shipments/{id:guid}",
            async (
                Guid id,
                UpdateCustomsShipmentRequest request,
                ISender sender,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                var command = new UpdateCustomsShipmentCommand(
                    id,
                    request.ShipmentNumber,
                    request.CertificateNumber,
                    request.OceanImportDetails,
                    request.OceanExportDetails,
                    request.DomesticImportDetails);

                var result = await sender.Send(command, ct);

                if (result.IsSuccess)
                    return Results.Ok();

                // Another user holds the soft lock: 409 so the UI keeps the edits as a local draft.
                return CustomsShipmentLocks.TryGetLocker(result.Error, out var lockedByName)
                    ? Results.Conflict(new { error = result.Error, lockedByName })
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsShipmentsEdit);
    }
}

public sealed record UpdateCustomsShipmentRequest(
    string? ShipmentNumber,
    string? CertificateNumber,
    UpdateOceanImportDetails? OceanImportDetails,
    UpdateOceanExportDetails? OceanExportDetails,
    UpdateDomesticImportDetails? DomesticImportDetails);
