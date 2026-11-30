using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.ReportAccess;

// ReportType of one shipment (active or inactive), used by the API to enforce report-scope permissions
// before reading or changing it. Null when the shipment does not exist.
public sealed record GetCustomsShipmentReportTypeQuery(Guid Id) : IRequest<ReportType?>;

public sealed class GetCustomsShipmentReportTypeQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<GetCustomsShipmentReportTypeQuery, ReportType?>
{
    public Task<ReportType?> Handle(GetCustomsShipmentReportTypeQuery query, CancellationToken ct) =>
        customsShipmentRepository.GetReportTypeAsync(query.Id, ct);
}
