using BuildingBlocks.Domain;
using Operations.Domain.Common;
using Operations.Domain.Enums;

namespace Operations.Domain.Entities.Fcl;

// Container fields the user can empty on purpose (a null value in an update means "not changed").
public enum ClearableContainerField
{
    ContainerNumber,
    Transporter,
    Vehicle,
    Driver,
    ActualArrivalDate,
    ActualArrivalTime,
    GateOutDate,
    GateOutTime,
    CheckOutFromThePort,
    MissingDocs,
    MissingDocsReceivedDate
}

public class OperationContainer : Entity<Guid>
{
    public const string InvalidNumberMessage =
        "Invalid container number: it must be 4 letters followed by 7 digits (e.g. MSCU1234567).";

    public Guid OperationId { get; private set; }

    public short Ordinal { get; private set; }

    public string? ContainerNumber { get; private set; }

    public ContainerType? ContainerType { get; private set; }

    // Import and Export: each container has its own destination.
    public string? Destination { get; private set; }

    // Import only: each container has its own free time.
    public DateOnly? FreeTimeTill { get; private set; }

    public DateOnly? RequiredLoadingDate { get; private set; }

    public TimeOnly? RequiredLoadingTime { get; private set; }

    public DateOnly? ActualArrivalDate { get; private set; }

    public TimeOnly? ActualArrivalTime { get; private set; }

    public DateOnly? GateOutDate { get; private set; }

    public TimeOnly? GateOutTime { get; private set; }

    public string? MissingDocs { get; private set; }

    public DateOnly? MissingDocsReceivedDate { get; private set; }

    public DateTime? CheckOutFromThePort { get; private set; }

    public Guid? TransporterId { get; private set; }

    public Transporter? Transporter { get; private set; }

    public Guid? DriverId { get; private set; }

    public Driver? Driver { get; private set; }

    public string? DriverName { get; private set; }

    public string? DriverMobile { get; private set; }

    public Guid? VehicleId { get; private set; }

    public Vehicle? Vehicle { get; private set; }

    // 2x20' merge decision, stored as a container id of the same operation:
    // same value on two containers = one truck, own id = kept separate, null = not decided.
    public Guid? TruckGroupId { get; private set; }

    public Operation Operation { get; private set; } = null!;

    public ICollection<ContainerUpdate> Updates { get; private set; }
        = new List<ContainerUpdate>();

    private OperationContainer()
    {
    }

    public OperationContainer(Guid operationId, short ordinal)
    {
        if (operationId == Guid.Empty)
            throw new ArgumentException("Operation is required.", nameof(operationId));

        if (ordinal < 1 || ordinal > 200)
            throw new ArgumentOutOfRangeException(
                nameof(ordinal),
                "Container ordinal must be between 1 and 200.");

        OperationId = operationId;
        Ordinal = ordinal;
    }

    public OperationContainer(
        Guid operationId,
        short ordinal,
        string containerNumber,
        ContainerType containerType,
        DateOnly requiredLoadingDate,
        TimeOnly requiredLoadingTime)
        : this(operationId, ordinal)
    {
        if (string.IsNullOrWhiteSpace(containerNumber))
            throw new ArgumentException(
                "Container number is required.",
                nameof(containerNumber));

        if (containerNumber.Trim().Length > 11)
            throw new ArgumentException(
                "Container number cannot exceed 11 characters.",
                nameof(containerNumber));

        ContainerNumber = containerNumber.Trim();
        ContainerType = containerType;
        RequiredLoadingDate = requiredLoadingDate;
        RequiredLoadingTime = requiredLoadingTime;
    }

    public void UpdateExportData(
        ContainerType? containerType,
        string? containerNumber,
        DateOnly? requiredLoadingDate,
        TimeOnly? requiredLoadingTime,
        string? destination,
        DateOnly? actualArrivalDate = null,
        TimeOnly? actualArrivalTime = null,
        DateOnly? gateOutDate = null,
        TimeOnly? gateOutTime = null,
        Guid? transporterId = null,
        Guid? vehicleId = null,
        Guid? driverId = null,
        string? missingDocs = null,
        DateOnly? missingDocsReceivedDate = null,
        string? driverName = null,
        string? driverMobile = null)
    {
        if (containerType.HasValue)
            ContainerType = containerType.Value;

        if (containerNumber is not null)
        {
            var normalized = containerNumber.Trim();

            if (normalized.Length == 0)
            {
                ContainerNumber = null;
            }
            else
            {
                if (normalized.Length > 11)
                    throw new ArgumentException(
                        "Container number cannot exceed 11 characters.",
                        nameof(containerNumber));

                if (!IsSameNumber(normalized))
                    ContainerNumber = normalized.ToUpperInvariant();
            }
        }

        if (requiredLoadingDate.HasValue)
            RequiredLoadingDate = requiredLoadingDate.Value;

        if (requiredLoadingTime.HasValue)
            RequiredLoadingTime = requiredLoadingTime.Value;

        UpdateDestination(destination);

        if (actualArrivalDate.HasValue)
            ActualArrivalDate = actualArrivalDate.Value;

        if (actualArrivalTime.HasValue)
            ActualArrivalTime = actualArrivalTime.Value;

        if (gateOutDate.HasValue)
            GateOutDate = gateOutDate.Value;

        if (gateOutTime.HasValue)
            GateOutTime = gateOutTime.Value;

        if (transporterId.HasValue)
            TransporterId = transporterId.Value;

        if (vehicleId.HasValue)
            VehicleId = vehicleId.Value;

        UpdateDriver(driverId, driverName, driverMobile);

        if (missingDocs is not null)
            MissingDocs = missingDocs;

        if (missingDocsReceivedDate.HasValue)
            MissingDocsReceivedDate = missingDocsReceivedDate.Value;
    }


    public void UpdateImportData(
        DateOnly? actualArrivalDate,
        TimeOnly? actualArrivalTime,
        DateOnly? gateOutDate,
        TimeOnly? gateOutTime,
        ContainerType? containerType,
        string? containerNumber,
        Guid? transporterId,
        Guid? vehicleId,
        Guid? driverId,
        DateTime? checkOutFromThePort,
        string? missingDocs,
        DateOnly? missingDocsReceivedDate,
        string? destination,
        DateOnly? freeTimeTill,
        string? driverName = null,
        string? driverMobile = null)
    {
        if (actualArrivalDate.HasValue)
            ActualArrivalDate = actualArrivalDate.Value;

        if (actualArrivalTime.HasValue)
            ActualArrivalTime = actualArrivalTime.Value;

        if (gateOutDate.HasValue)
            GateOutDate = gateOutDate.Value;

        if (gateOutTime.HasValue)
            GateOutTime = gateOutTime.Value;

        if (containerType.HasValue)
            ContainerType = containerType.Value;

        if (containerNumber is not null)
        {
            var normalized = containerNumber.Trim();

            if (normalized.Length == 0)
            {
                ContainerNumber = null;
            }
            else
            {
                if (normalized.Length > 11)
                    throw new ArgumentException(
                        "Container number cannot exceed 11 characters.",
                        nameof(containerNumber));

                if (!IsSameNumber(normalized))
                    ContainerNumber = normalized.ToUpperInvariant();
            }
        }

        if (transporterId.HasValue)
            TransporterId = transporterId.Value;

        if (vehicleId.HasValue)
            VehicleId = vehicleId.Value;

        UpdateDriver(driverId, driverName, driverMobile);

        if (checkOutFromThePort.HasValue)
            CheckOutFromThePort = checkOutFromThePort.Value;

        if (missingDocs is not null)
            MissingDocs = missingDocs;

        if (missingDocsReceivedDate.HasValue)
            MissingDocsReceivedDate = missingDocsReceivedDate.Value;

        UpdateDestination(destination);

        if (freeTimeTill.HasValue)
            FreeTimeTill = freeTimeTill.Value;
    }

    // A driver from the list is stored by id, any other driver as typed. Nothing sent = not changed.
    private void UpdateDriver(Guid? driverId, string? driverName, string? driverMobile)
    {
        var name = string.IsNullOrWhiteSpace(driverName) ? null : driverName.Trim();
        var mobile = IdentifierNormalizer.Normalize(driverMobile);

        if (driverId is null && name is null && mobile is null)
            return;

        DriverId = driverId;
        DriverName = driverId.HasValue ? null : name;
        DriverMobile = driverId.HasValue ? null : mobile;
    }

    // Blank and unchanged numbers are accepted, so older records with a wrong number can still be edited.
    public bool AcceptsNumber(string? containerNumber)
    {
        if (string.IsNullOrWhiteSpace(containerNumber))
            return true;

        var number = containerNumber.Trim();

        return IsSameNumber(number) ||
               (number.Length == 11 &&
                number[..4].All(char.IsAsciiLetter) &&
                number[4..].All(char.IsAsciiDigit));
    }

    private bool IsSameNumber(string number) =>
        string.Equals(ContainerNumber, number, StringComparison.OrdinalIgnoreCase);

    public void ClearFields(IEnumerable<ClearableContainerField> fields)
    {
        foreach (var field in fields)
        {
            switch (field)
            {
                case ClearableContainerField.ContainerNumber:
                    ContainerNumber = null;
                    break;
                case ClearableContainerField.Transporter:
                    TransporterId = null;
                    break;
                case ClearableContainerField.Vehicle:
                    VehicleId = null;
                    break;
                case ClearableContainerField.Driver:
                    DriverId = null;
                    DriverName = null;
                    DriverMobile = null;
                    break;
                case ClearableContainerField.ActualArrivalDate:
                    ActualArrivalDate = null;
                    break;
                case ClearableContainerField.ActualArrivalTime:
                    ActualArrivalTime = null;
                    break;
                case ClearableContainerField.GateOutDate:
                    GateOutDate = null;
                    break;
                case ClearableContainerField.GateOutTime:
                    GateOutTime = null;
                    break;
                case ClearableContainerField.CheckOutFromThePort:
                    CheckOutFromThePort = null;
                    break;
                case ClearableContainerField.MissingDocs:
                    MissingDocs = null;
                    break;
                case ClearableContainerField.MissingDocsReceivedDate:
                    MissingDocsReceivedDate = null;
                    break;
            }
        }
    }

    public void AssignTruckGroup(Guid truckGroupId)
    {
        if (truckGroupId == Guid.Empty)
            throw new ArgumentException("Truck group is required.", nameof(truckGroupId));

        TruckGroupId = truckGroupId;
    }

    public void InitializeImportData(
        string destination,
        DateOnly freeTimeTill)
    {
        UpdateDestination(destination);
        FreeTimeTill = freeTimeTill;
    }

    private void UpdateDestination(string? destination)
    {
        if (destination is null)
            return;

        var normalized = destination.Trim();

        if (normalized.Length == 0)
            throw new ArgumentException(
                "Destination cannot be empty.",
                nameof(destination));

        if (normalized.Length > 200)
            throw new ArgumentException(
                "Destination cannot exceed 200 characters.",
                nameof(destination));

        Destination = normalized;
    }
}
