using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.CloseCustomsShipment;

public sealed class CloseCustomsShipmentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<CloseCustomsShipmentCommand, Result>
{
    public async Task<Result> Handle(
        CloseCustomsShipmentCommand cmd,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        if (shipment is null)
            return Result.Failure("Customs shipment was not found.");

        if (shipment.Status == CustomsShipmentStatus.Closed)
            return Result.Failure("Customs shipment is already closed.");

        // Soft lock: cannot close a shipment another user is editing (the API answers 409 Conflict).
        var now = clock.GetUtcNow().UtcDateTime;
        if (CustomsShipmentLocks.IsLockedByOther(shipment, currentUser.UserId, now))
            return Result.Failure(CustomsShipmentLocks.ConflictError("close", shipment));

        shipment.Status = CustomsShipmentStatus.Closed;
        shipment.ClosedAtUtc = DateTime.UtcNow;
        shipment.ReleaseLock();

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
