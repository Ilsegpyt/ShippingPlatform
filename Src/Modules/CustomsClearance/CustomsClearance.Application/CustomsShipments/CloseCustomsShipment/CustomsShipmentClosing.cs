using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.CustomsShipments.CloseCustomsShipment;

/** Shared close step (manual close and Ocean import auto-close): status, close audit, lock release. */
public static class CustomsShipmentClosing
{
    public const string OceanImportManualCloseError =
        "Ocean Import shipments close automatically when the stage reaches port release.";

    public static async Task CloseAsync(
        CustomsShipment shipment,
        ICurrentUser currentUser,
        DateTime utcNow,
        CancellationToken ct)
    {
        shipment.Status = CustomsShipmentStatus.Closed;
        shipment.ClosedAtUtc = utcNow;
        shipment.ClosedByUserId = currentUser.UserId == Guid.Empty ? null : currentUser.UserId.ToString();
        shipment.ClosedByName = await CustomsShipmentLocks.UserNameAsync(currentUser, ct) is { Length: > 0 } name
            ? name.Trim()
            : "User";
        shipment.ReleaseLock();
    }
}
