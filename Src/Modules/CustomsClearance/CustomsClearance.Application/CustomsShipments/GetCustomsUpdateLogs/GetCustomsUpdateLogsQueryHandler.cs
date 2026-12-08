using BuildingBlocks.Application;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.GetCustomsUpdateLogs;

public sealed class GetCustomsUpdateLogsQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    IOceanImportHouseRepository oceanImportHouseRepository)
    : IRequestHandler<
        GetCustomsUpdateLogsQuery,
        Result<IReadOnlyList<CustomsUpdateLog>>>
{
    public async Task<Result<IReadOnlyList<CustomsUpdateLog>>> Handle(
        GetCustomsUpdateLogsQuery query,
        CancellationToken ct)
    {
        // Inactive shipments keep their read-only update history.
        if (!await customsShipmentRepository.ExistsIncludingInactiveAsync(query.ShipmentId, ct))
            return Result.Failure<IReadOnlyList<CustomsUpdateLog>>("Customs shipment was not found.");

        if (query.HouseId is { } houseId)
        {
            var breakdown = await oceanImportHouseRepository.GetByShipmentIdAsync(query.ShipmentId, ct);
            var house = breakdown?.Houses.SingleOrDefault(x => x.Id == houseId);

            if (house is null)
                return Result.Failure<IReadOnlyList<CustomsUpdateLog>>("House was not found.");

            // The first house uses the shipment's own history below.
            if (!house.IsFirst)
                return Result.Success<IReadOnlyList<CustomsUpdateLog>>(
                    house.UpdateLogs.OrderByDescending(x => x.UpdatedAtUtc).ToList());
        }

        var logs = await customsShipmentRepository.GetUpdateLogsAsync(query.ShipmentId, ct);

        return Result.Success(logs);
    }
}
