using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.ReportAccess;

// Status, active flag and creator of one shipment (active or inactive), used by the API to enforce the
// Closed creator scope of report executives. Null when the shipment does not exist.
public sealed record GetCustomsShipmentAccessInfoQuery(Guid Id) : IRequest<CustomsShipmentAccessInfo?>;

public sealed record CustomsShipmentAccessInfo(
    CustomsShipmentStatus Status,
    bool IsDeleted,
    string? CreatedByUserId);

public sealed class GetCustomsShipmentAccessInfoQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<GetCustomsShipmentAccessInfoQuery, CustomsShipmentAccessInfo?>
{
    public Task<CustomsShipmentAccessInfo?> Handle(GetCustomsShipmentAccessInfoQuery query, CancellationToken ct) =>
        customsShipmentRepository.GetAccessInfoAsync(query.Id, ct);
}
