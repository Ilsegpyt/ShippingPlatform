using BuildingBlocks.Application;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.GetCustomsDashboardShipments;

// Dashboard dataset: every active (not inactive) shipment, Open and Closed, unpaged — like the FCL and FTL
// dashboards. ReportType null = all reports. Details and containers only; update logs are not loaded.
public sealed record GetCustomsDashboardShipmentsQuery(ReportType? ReportType)
    : IRequest<Result<IReadOnlyList<CustomsShipment>>>;

public sealed class GetCustomsDashboardShipmentsQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<GetCustomsDashboardShipmentsQuery, Result<IReadOnlyList<CustomsShipment>>>
{
    public async Task<Result<IReadOnlyList<CustomsShipment>>> Handle(
        GetCustomsDashboardShipmentsQuery query,
        CancellationToken ct) =>
        Result.Success(await customsShipmentRepository.GetForDashboardAsync(query.ReportType, ct));
}
