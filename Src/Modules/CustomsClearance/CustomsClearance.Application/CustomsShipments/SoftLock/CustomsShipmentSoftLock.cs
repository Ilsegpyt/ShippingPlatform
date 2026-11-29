using System.Text.RegularExpressions;
using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.SoftLock;

// Soft lock (concurrency control) for Open customs shipments, same behaviour as FCL operations:
// Lock acquires or renews (heartbeat), Unlock releases (own lock, expired lock or forced), Take over seizes it.
// A lock expires after TimeoutMinutes without renewal.

public sealed record CustomsLockDto(
    bool IsLocked,
    Guid? LockedByUserId,
    string? LockedByName,
    DateTime? LockedAtUtc);

public sealed record LockCustomsShipmentCommand(Guid Id) : IRequest<Result<CustomsLockDto>>;

public sealed record UnlockCustomsShipmentCommand(Guid Id, bool Force = false) : IRequest<Result<bool>>;

public sealed record TakeOverCustomsShipmentCommand(Guid Id) : IRequest<Result<CustomsLockDto>>;

/** Shared lock rules and the conflict message the API turns into 409 { error, lockedByName }. */
public static partial class CustomsShipmentLocks
{
    public const int TimeoutMinutes = 10;

    public static bool IsLockedByOther(CustomsShipment shipment, Guid userId, DateTime utcNow) =>
        shipment.IsLockActive(utcNow, TimeoutMinutes) &&
        shipment.LockedByUserId.HasValue &&
        shipment.LockedByUserId.Value != userId;

    public static string LockerName(CustomsShipment shipment) =>
        string.IsNullOrWhiteSpace(shipment.LockedByName) ? "another user" : shipment.LockedByName!;

    // e.g. "Cannot save: shipment is currently locked by Ahmed."
    public static string ConflictError(string action, CustomsShipment shipment) =>
        $"Cannot {action}: shipment is currently locked by {LockerName(shipment)}.";

    public static bool TryGetLocker(string? error, out string lockedByName)
    {
        var match = error is null ? null : ConflictPattern().Match(error);
        lockedByName = match is { Success: true } ? match.Groups[1].Value : "";
        return match is { Success: true };
    }

    public static CustomsLockDto ToDto(CustomsShipment shipment) =>
        new(shipment.LockedByUserId.HasValue, shipment.LockedByUserId, shipment.LockedByName, shipment.LockedAtUtc);

    public static async Task<string?> UserNameAsync(ICurrentUser currentUser, CancellationToken ct)
    {
        try
        {
            return await currentUser.GetUserNameAsync(ct);
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"^Cannot [^:]+: shipment is currently locked by (.+)\.$")]
    private static partial Regex ConflictPattern();
}

public sealed class LockCustomsShipmentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<LockCustomsShipmentCommand, Result<CustomsLockDto>>
{
    public async Task<Result<CustomsLockDto>> Handle(LockCustomsShipmentCommand cmd, CancellationToken ct)
    {
        // Active shipments only: inactive ones read as not found.
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        if (shipment is null)
            return Result.Failure<CustomsLockDto>("Customs shipment was not found.");

        if (shipment.Status == CustomsShipmentStatus.Closed)
            return Result.Failure<CustomsLockDto>("Closed customs shipments are read-only.");

        var userId = currentUser.UserId;
        if (userId == Guid.Empty)
            return Result.Failure<CustomsLockDto>("Sign in again to edit this shipment.");

        var now = clock.GetUtcNow().UtcDateTime;
        if (CustomsShipmentLocks.IsLockedByOther(shipment, userId, now))
            return Result.Failure<CustomsLockDto>(CustomsShipmentLocks.ConflictError("edit", shipment));

        // Free, expired or already ours: acquire / renew.
        shipment.AcquireLock(userId, await CustomsShipmentLocks.UserNameAsync(currentUser, ct), now);
        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success(CustomsShipmentLocks.ToDto(shipment));
    }
}

public sealed class UnlockCustomsShipmentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<UnlockCustomsShipmentCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(UnlockCustomsShipmentCommand cmd, CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        if (shipment is null)
            return Result.Failure<bool>("Customs shipment was not found.");

        var now = clock.GetUtcNow().UtcDateTime;

        // Not locked, or the lock already expired: treat as unlocked (and clear a stale holder).
        if (!shipment.IsLockActive(now, CustomsShipmentLocks.TimeoutMinutes))
        {
            if (shipment.LockedByUserId.HasValue)
            {
                shipment.ReleaseLock();
                await customsClearanceUnitOfWork.SaveChangesAsync(ct);
            }

            return Result.Success(true);
        }

        if (shipment.LockedByUserId == currentUser.UserId || cmd.Force)
        {
            shipment.ReleaseLock();
            await customsClearanceUnitOfWork.SaveChangesAsync(ct);
            return Result.Success(true);
        }

        return Result.Failure<bool>($"Cannot unlock shipment locked by {CustomsShipmentLocks.LockerName(shipment)}.");
    }
}

public sealed class TakeOverCustomsShipmentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<TakeOverCustomsShipmentCommand, Result<CustomsLockDto>>
{
    public async Task<Result<CustomsLockDto>> Handle(TakeOverCustomsShipmentCommand cmd, CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        if (shipment is null)
            return Result.Failure<CustomsLockDto>("Customs shipment was not found.");

        if (shipment.Status == CustomsShipmentStatus.Closed)
            return Result.Failure<CustomsLockDto>("Closed customs shipments are read-only.");

        var userId = currentUser.UserId;
        if (userId == Guid.Empty)
            return Result.Failure<CustomsLockDto>("Sign in again to take over this shipment.");

        // Seize the lock unconditionally (authorized by the take-over permission).
        var userName = await CustomsShipmentLocks.UserNameAsync(currentUser, ct);
        shipment.AcquireLock(userId, userName ?? "Manager", clock.GetUtcNow().UtcDateTime);
        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success(CustomsShipmentLocks.ToDto(shipment));
    }
}
