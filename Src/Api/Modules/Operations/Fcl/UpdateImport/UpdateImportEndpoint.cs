using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using Operations.Application.Operations.UpdateImport;
using Operations.Domain.Entities.Fcl;
using Operations.Domain.Enums;

namespace Api.Modules.Operations.Fcl.UpdateImport;

public static class UpdateImportEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/operations/{operationId:guid}/import",
            async (
                Guid operationId,
                UpdateImportRequest request,
                ISender sender,
                CancellationToken ct) =>
            {
                var command = new UpdateImportCommand(
                    operationId,
                    request.ShipmentNumber,
                    request.CertificateNumber,
                    request.InvoicesReceivedDate,
                    request.Containers
                        .Select(x => new UpdateImportContainerItem(
                            x.ContainerId,
                            x.ActualArrivalDate,
                            x.ActualArrivalTime,
                            x.GateOutDate,
                            x.GateOutTime,
                            x.ContainerType,
                            x.ContainerNumber,
                            x.TransporterId,
                            x.VehicleId,
                            x.DriverId,
                            x.CheckOutFromThePort,
                            x.MissingDocs,
                            x.MissingDocsReceivedDate,
                            x.Destination,
                            x.FreeTimeTill,
                            x.CarNumber,
                            x.DriverName,
                            x.DriverMobile,
                            x.TruckGroupId,
                            x.ClearFields))
                        .ToList(),
                    request.RequiredOffloadingDate,
                    request.RequiredOffloadingTime,
                    request.TerminalId,
                    request.ClearTerminal,
                    request.ClearInvoicesReceivedDate);

                var result = await sender.Send(command, ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            })
            .RequirePermission(PermissionCatalog.OperationsEdit);
    }
}

public sealed record UpdateImportRequest(
    string? ShipmentNumber,
    string? CertificateNumber,
    DateTime? InvoicesReceivedDate,
    IReadOnlyCollection<UpdateImportContainerRequest> Containers,
    DateOnly? RequiredOffloadingDate = null,
    TimeOnly? RequiredOffloadingTime = null,
    Guid? TerminalId = null,
    bool ClearTerminal = false,
    bool ClearInvoicesReceivedDate = false);

public sealed record UpdateImportContainerRequest(
    Guid ContainerId,

    DateOnly? ActualArrivalDate,
    TimeOnly? ActualArrivalTime,

    DateOnly? GateOutDate,
    TimeOnly? GateOutTime,

    ContainerType? ContainerType,
    string? ContainerNumber,

    Guid? TransporterId,
    Guid? VehicleId,
    Guid? DriverId,

    DateTime? CheckOutFromThePort,

    string? MissingDocs,
    DateOnly? MissingDocsReceivedDate,

    string? Destination,
    DateOnly? FreeTimeTill,
    string? CarNumber = null,
    string? DriverName = null,
    string? DriverMobile = null,
    Guid? TruckGroupId = null,
    IReadOnlyCollection<ClearableContainerField>? ClearFields = null);
