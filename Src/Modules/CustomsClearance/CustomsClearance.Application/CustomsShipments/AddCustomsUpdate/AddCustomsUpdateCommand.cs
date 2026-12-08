using BuildingBlocks.Application;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.AddCustomsUpdate;

public sealed record AddCustomsUpdateCommand(
    Guid ShipmentId,
    string UpdateText,
    Guid? HouseId = null) // Consolidation: the house this update is about
    : IRequest<Result>;
