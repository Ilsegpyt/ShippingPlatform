using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.AddCustomsUpdate;

public sealed class AddCustomsUpdateCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser)
    : IRequestHandler<AddCustomsUpdateCommand, Result>
{
    public async Task<Result> Handle(
        AddCustomsUpdateCommand cmd,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.ShipmentId, ct);

        if (shipment is null)
            return Result.Failure("Customs shipment was not found.");

        if (shipment.Status == CustomsShipmentStatus.Closed)
            return Result.Failure("Closed customs shipments are read-only.");

        var updateText = cmd.UpdateText.Trim();

        var log = new CustomsUpdateLog
        {
            ShipmentId = shipment.Id,
            UpdateText = updateText,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedBy = await currentUser.GetUserNameAsync(ct)
        };

        // Ocean Import updates belong to a house, the first one when none is named. Other reports have no houses.
        var house = shipment.Houses.SingleOrDefault(x => cmd.HouseId is { } houseId ? x.Id == houseId : x.IsFirst);

        if (house is null && cmd.HouseId is not null)
            return Result.Failure("House was not found.");

        // Append to the history archive and refresh the grid snapshot.
        log.HouseId = house?.Id;
        customsShipmentRepository.AddUpdateLog(log);

        if (house is not null)
            house.LatestUpdate = updateText;

        if (house is null || house.IsFirst)
            shipment.LatestUpdate = updateText;

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
