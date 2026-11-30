using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Application.CustomsShipments.SoftLock;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using FluentValidation;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.CostStatus;

// COST STATUS of a closed Ocean Import shipment: SENT first, then RECEIVED by a different user.
// Both steps are one-way (no undo). Super Admin is exempt from the different-user rule;
// the API resolves CallerIsSuperAdmin from the Identity module (this module never reads Identity tables).

public sealed record MarkCustomsCostSentCommand(Guid Id) : IRequest<Result>;

public sealed record MarkCustomsCostReceivedCommand(Guid Id, bool CallerIsSuperAdmin = false) : IRequest<Result>;

public sealed class MarkCustomsCostSentCommandValidator : AbstractValidator<MarkCustomsCostSentCommand>
{
    public MarkCustomsCostSentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class MarkCustomsCostReceivedCommandValidator : AbstractValidator<MarkCustomsCostReceivedCommand>
{
    public MarkCustomsCostReceivedCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

internal static class CustomsCostStatusRules
{
    public static Result CheckEligible(CustomsShipment? shipment)
    {
        if (shipment is null || shipment.IsDeleted)
            return Result.Failure("Customs shipment was not found.");

        if (shipment.ReportType != ReportType.OceanImport)
            return Result.Failure("Cost status applies to Ocean Import shipments only.");

        if (shipment.Status != CustomsShipmentStatus.Closed)
            return Result.Failure("Cost status can be set only on closed shipments.");

        return Result.Success();
    }

    public static string? UserId(ICurrentUser currentUser) =>
        currentUser.UserId == Guid.Empty ? null : currentUser.UserId.ToString();

    public static async Task<string> UserNameAsync(ICurrentUser currentUser, CancellationToken ct) =>
        await CustomsShipmentLocks.UserNameAsync(currentUser, ct) is { Length: > 0 } name ? name.Trim() : "User";
}

public sealed class MarkCustomsCostSentCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<MarkCustomsCostSentCommand, Result>
{
    public async Task<Result> Handle(MarkCustomsCostSentCommand cmd, CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        var eligible = CustomsCostStatusRules.CheckEligible(shipment);
        if (eligible.IsFailure)
            return eligible;

        if (shipment!.CostSentAtUtc is not null)
            return Result.Failure("Cost is already marked as sent.");

        shipment.CostSentAtUtc = clock.GetUtcNow().UtcDateTime;
        shipment.CostSentByUserId = CustomsCostStatusRules.UserId(currentUser);
        shipment.CostSentByName = await CustomsCostStatusRules.UserNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}

public sealed class MarkCustomsCostReceivedCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<MarkCustomsCostReceivedCommand, Result>
{
    public async Task<Result> Handle(MarkCustomsCostReceivedCommand cmd, CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.Id, ct);

        var eligible = CustomsCostStatusRules.CheckEligible(shipment);
        if (eligible.IsFailure)
            return eligible;

        if (shipment!.CostSentAtUtc is null)
            return Result.Failure("Cost must be marked as sent before it can be marked as received.");

        if (shipment.CostReceivedAtUtc is not null)
            return Result.Failure("Cost is already marked as received.");

        var userId = CustomsCostStatusRules.UserId(currentUser);
        if (!cmd.CallerIsSuperAdmin &&
            userId is not null &&
            string.Equals(shipment.CostSentByUserId, userId, StringComparison.OrdinalIgnoreCase))
            return Result.Failure("A different user must mark the cost as received (you marked it as sent).");

        shipment.CostReceivedAtUtc = clock.GetUtcNow().UtcDateTime;
        shipment.CostReceivedByUserId = userId;
        shipment.CostReceivedByName = await CustomsCostStatusRules.UserNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
