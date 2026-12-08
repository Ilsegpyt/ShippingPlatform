
using BuildingBlocks.Application;
using MediatR;
using Operations.Domain.Entities.Fcl;
using Operations.Domain.Enums;

namespace Operations.Application.Operations.UpdateImport;

public sealed record UpdateImportCommand(
    Guid OperationId,

    // Operation
    string? ShipmentNumber,
    string? CertificateNumber,
    DateTime? InvoicesReceivedDate,

    // Containers
    IReadOnlyCollection<UpdateImportContainerItem> Containers,

    DateOnly? RequiredOffloadingDate = null,
    TimeOnly? RequiredOffloadingTime = null,
    Guid? TerminalId = null,
    bool ClearTerminal = false,
    bool ClearInvoicesReceivedDate = false
) : IRequest<Result<bool>>;

public sealed record UpdateImportContainerItem(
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

    // Editable per container
    string? Destination,
    DateOnly? FreeTimeTill,
    string? CarNumber = null,
    string? DriverName = null,
    string? DriverMobile = null,
    Guid? TruckGroupId = null,
    IReadOnlyCollection<ClearableContainerField>? ClearFields = null
);
