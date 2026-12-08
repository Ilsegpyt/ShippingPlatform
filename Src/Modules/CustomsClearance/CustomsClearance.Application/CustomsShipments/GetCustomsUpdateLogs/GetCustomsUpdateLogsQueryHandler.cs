using BuildingBlocks.Application;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.GetCustomsUpdateLogs;

public sealed class GetCustomsUpdateLogsQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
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

        // Ocean Import history is per house, the first one when none is named. Other reports have no houses.
        var houseIds = await customsShipmentRepository.GetHouseIdsAsync(query.ShipmentId, ct);

        if (query.HouseId is { } requested && !houseIds.Contains(requested))
            return Result.Failure<IReadOnlyList<CustomsUpdateLog>>("House was not found.");

        var houseId = query.HouseId ?? (houseIds.Count > 0 ? houseIds[0] : null);

        var logs = await customsShipmentRepository.GetUpdateLogsAsync(query.ShipmentId, houseId, ct);

        return Result.Success(logs);
    }
}
