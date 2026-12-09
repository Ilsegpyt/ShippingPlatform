using BuildingBlocks.Application;
using Customers.Contracts;
using MediatR;
using Operations.Application.Abstractions;
using Operations.Application.Operations.GetAllOperations;

namespace Operations.Application.Operations.SearchOperations;

public sealed class SearchOperationsQueryHandler(
    IOperationRepository repository,
    ICustomerQueries customerQueries)
    : IRequestHandler<SearchOperationsQuery, Result<AdvancedOperationsSearchResponse<OperationDto>>>
{
    public async Task<Result<AdvancedOperationsSearchResponse<OperationDto>>> Handle(
        SearchOperationsQuery query,
        CancellationToken cancellationToken)
    {
        OperationSearchPage pageResult;
        try
        {
            pageResult = await repository.SearchWithDetailsAsync(query.Request, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<AdvancedOperationsSearchResponse<OperationDto>>(ex.Message);
        }

        var customerIds = pageResult.Items
            .Select(operation => operation.ClientId)
            .Distinct()
            .ToArray();
        var customers = await customerQueries.GetByIdsAsync(customerIds, cancellationToken);
        var clientNames = customers.ToDictionary(customer => customer.CustomerId, customer => customer.CompanyName);

        IReadOnlyList<OperationDto> response = pageResult.Items
            .Select(operation => new OperationDto(
                operation.Id,
                operation.CreatedAtUtc,
                operation.CreatedByName,
                operation.ClientId,
                clientNames.GetValueOrDefault(operation.ClientId),
                operation.ShippingLineId,
                operation.ShippingLine.Name,
                operation.ShippingLine.Abbreviation,
                operation.OperationType.ToString(),
                operation.Status.ToString(),
                operation.Source.ToString(),
                operation.ShipmentNumber,
                operation.CertificateNumber,
                operation.InvoicesReceivedDate,
                operation.DeliveredAtUtc,
                operation.DeliveredByUserId,
                operation.ReopenedAtUtc,
                operation.ReopenedByUserId,
                operation.ReopenReason,
                operation.NumberOfContainers,

                operation.ImportDetails is { } importDetails
                    ? new ImportDetailsDto(
                        importDetails.Id,
                        importDetails.MBLNumber,
                        importDetails.PODId,
                        importDetails.POD.Name,
                        importDetails.POD.Code,
                        importDetails.RequiredOffloadingDate,
                        importDetails.RequiredOffloadingTime,
                        importDetails.TerminalId,
                        importDetails.Terminal?.Name,
                        importDetails.Terminal?.Code)
                    : null,

                operation.ExportDetails is { } exportDetails
                    ? new ExportDetailsDto(
                        exportDetails.Id,
                        exportDetails.ClearanceType.ToString(),
                        exportDetails.BookingNumber,
                        exportDetails.POLId,
                        exportDetails.POL.Name,
                        exportDetails.POL.Code,
                        exportDetails.POWId,
                        exportDetails.POW?.Name,
                        exportDetails.POW?.Code,
                        exportDetails.CutOffDate,
                        exportDetails.Customs,
                        exportDetails.PODId,
                        exportDetails.POD?.Name,
                        exportDetails.POD?.Code,
                        exportDetails.TerminalId,
                        exportDetails.Terminal?.Name,
                        exportDetails.Terminal?.Code)
                    : null,

                operation.Containers
                    .OrderBy(container => container.Ordinal)
                    .Select(container => new OperationContainerDto(
                        container.Id,
                        container.OperationId,
                        container.Ordinal,
                        container.ContainerNumber,
                        container.ContainerType?.ToString(),
                        container.Destination,
                        container.FreeTimeTill,
                        container.RequiredLoadingDate,
                        container.RequiredLoadingTime,
                        container.ActualArrivalDate,
                        container.ActualArrivalTime,
                        container.GateOutDate,
                        container.GateOutTime,
                        container.MissingDocs,
                        container.MissingDocsReceivedDate,
                        container.CheckOutFromThePort,
                        container.TransporterId,
                        container.Transporter?.Name,
                        container.DriverId,
                        container.Driver?.DriverNumber,
                        container.DriverName ?? container.Driver?.Name,
                        container.DriverMobile ?? container.Driver?.MobileNumber,
                        container.VehicleId,
                        container.Vehicle?.CarNumber,
                        container.TruckGroupId,

                        container.Updates
                            .OrderByDescending(update => update.CreatedAtUtc)
                            .Select(update => new ContainerUpdateDto(
                                update.Id,
                                update.OperationContainerId,
                                update.Details,
                                update.CreatedAtUtc,
                                update.CreatedByUserId,
                                update.CreatedByName))
                            .ToList()
                    ))
                    .ToList(),
                operation.IsDeleted,
                operation.DeletedAtUtc,
                operation.DeletedByUserId,
                operation.DeletedByName,
                operation.LockedByUserId,
                operation.LockedByName,
                operation.LockedAtUtc,
                operation.DeliveredByName
            ))
            .ToList();

        var page = Math.Max(1, query.Request.Page);
        var pageSize = Math.Clamp(query.Request.PageSize, 1, 200);
        return Result.Success(new AdvancedOperationsSearchResponse<OperationDto>(
            response, pageResult.TotalCount, page, pageSize));
    }
}
