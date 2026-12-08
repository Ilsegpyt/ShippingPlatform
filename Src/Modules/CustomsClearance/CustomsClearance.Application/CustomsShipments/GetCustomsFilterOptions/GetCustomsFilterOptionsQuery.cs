using BuildingBlocks.Application;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.GetCustomsFilterOptions;

// Rule dropdown values that exist on shipments of one tab (no cascading).
// ReportType / Status null = all; IsDeleted = the Inactive archive.
public sealed record GetCustomsFilterOptionsQuery(
    ReportType? ReportType,
    CustomsShipmentStatus? Status,
    bool IsDeleted = false,
    IReadOnlyCollection<ReportType>? ReportTypes = null,
    string? CreatedByUserId = null) // non-null: only shipments created by this user (executive Closed scope)
    : IRequest<Result<CustomsFilterOptions>>;

// ClientIds are resolved to names by the API (clients live in the Customers module).
public sealed record CustomsFilterOptions(
    IReadOnlyList<Guid> ClientIds,
    IReadOnlyList<string> Pods,
    IReadOnlyList<string> Pols,
    IReadOnlyList<string> ShippingLines,
    IReadOnlyList<string> Terminals,
    IReadOnlyList<string> ContainerTypes,
    IReadOnlyList<string> ClearanceTypes,
    IReadOnlyList<string> Tracks,
    IReadOnlyList<string> CurrentStages,
    IReadOnlyList<string> CustomsAreas,
    IReadOnlyList<string> CertificationTypes,
    IReadOnlyList<string> ShipmentTypes,
    IReadOnlyList<string> Factories);

public sealed class GetCustomsFilterOptionsQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<GetCustomsFilterOptionsQuery, Result<CustomsFilterOptions>>
{
    public async Task<Result<CustomsFilterOptions>> Handle(
        GetCustomsFilterOptionsQuery query,
        CancellationToken ct) =>
        Result.Success(await customsShipmentRepository.GetFilterOptionsAsync(
            query.ReportType,
            query.Status,
            query.IsDeleted,
            query.ReportTypes,
            query.CreatedByUserId,
            ct));
}
