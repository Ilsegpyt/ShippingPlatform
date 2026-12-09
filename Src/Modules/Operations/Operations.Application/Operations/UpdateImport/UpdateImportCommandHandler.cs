
using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using MediatR;
using Operations.Application.Abstractions;
using Operations.Application.Common;
using Operations.Domain.Entities;
using Operations.Domain.Entities.Fcl;
using Operations.Domain.Enums;

namespace Operations.Application.Operations.UpdateImport;

public sealed class UpdateImportCommandHandler(
    IOperationRepository operationRepository,
    IVehicleRepository vehicleRepository,
    IDriverRepository driverRepository,
    IOperationsUnitOfWork unitOfWork,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateImportCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(
        UpdateImportCommand command,
        CancellationToken ct)
    {
        var operation =
            await operationRepository.GetByIdForUpdateAsync(
                command.OperationId,
                ct);

        if (operation is null)
            return Result.Failure<bool>("Operation not found.");

        if (operation.OperationType != OperationType.Import)
            return Result.Failure<bool>(
                "This operation is not an Import operation.");

        if (operation.Status == OperationStatus.Delivered)
            return Result.Failure<bool>(
                "Delivered operations cannot be edited. Reopen the operation first.");

        var now = DateTime.UtcNow;
        var userId = currentUser.UserId;
        if (operation.IsLockActive(now, 10) && operation.LockedByUserId.HasValue && operation.LockedByUserId.Value != userId)
        {
            var locker = string.IsNullOrWhiteSpace(operation.LockedByName) ? "another user" : operation.LockedByName;
            return Result.Failure<bool>($"Cannot save: operation is currently locked by {locker}.");
        }

        var duplicateContainer = command.Containers
            .GroupBy(x => x.ContainerId)
            .FirstOrDefault(g => g.Count() > 1);

        if (duplicateContainer is not null)
            return Result.Failure<bool>(
                "A container can only appear once in the request.");

        var operationContainerIds = operation.Containers
            .Select(x => x.Id)
            .ToHashSet();

        var invalidContainer = command.Containers
            .FirstOrDefault(
                x => !operationContainerIds.Contains(x.ContainerId));

        if (invalidContainer is not null)
            return Result.Failure<bool>(
                $"Container '{invalidContainer.ContainerId}' does not belong to this operation.");

        // Validate all referenced entities before modifying the operation.
        var newlyAddedVehicles = new Dictionary<string, Vehicle>(StringComparer.OrdinalIgnoreCase);
        var typedDrivers = new TypedDriverResolver(driverRepository);

        foreach (var item in command.Containers)
        {
            if (!operation.Containers.First(x => x.Id == item.ContainerId).AcceptsNumber(item.ContainerNumber))
                return Result.Failure<bool>(OperationContainer.InvalidNumberMessage);

            if (item.TruckGroupId.HasValue &&
                operation.Containers.All(x => x.Id != item.TruckGroupId.Value))
            {
                return Result.Failure<bool>(
                    "Containers can only be merged with a container of the same operation.");
            }

            if (item.TransporterId.HasValue &&
                !await operationRepository.ActiveTransporterExistsAsync(
                    item.TransporterId.Value, ct))
            {
                return Result.Failure<bool>(
                    $"Transporter '{item.TransporterId}' does not exist or is inactive.");
            }

            if (item.DriverId.HasValue &&
                !await operationRepository.ActiveDriverExistsAsync(
                    item.DriverId.Value, ct))
            {
                return Result.Failure<bool>(
                    $"Driver '{item.DriverId}' does not exist or is inactive.");
            }

            if (item.VehicleId.HasValue && string.IsNullOrWhiteSpace(item.CarNumber) &&
                !await operationRepository.ActiveVehicleExistsAsync(
                    item.VehicleId.Value, ct))
            {
                return Result.Failure<bool>(
                    $"Vehicle '{item.VehicleId}' does not exist or is inactive.");
            }
        }

        if (!string.IsNullOrWhiteSpace(command.ShipmentNumber) &&
            await operationRepository.ShipmentNumberExistsAsync(command.ShipmentNumber, operation.Id, ct))
        {
            return Result.Failure<bool>(
                $"رقم الشحنة (Shipment #) '{command.ShipmentNumber.Trim()}' مسجل بالفعل لعملية أخرى.");
        }

        if (operation.ImportDetails is not null &&
            !string.IsNullOrWhiteSpace(operation.ImportDetails.MBLNumber) &&
            await operationRepository.MblNumberExistsAsync(operation.ImportDetails.MBLNumber, operation.Id, ct))
        {
            return Result.Failure<bool>(
                $"رقم بوليصة الشحن (M/BL) '{operation.ImportDetails.MBLNumber.Trim()}' مسجل بالفعل لشحنة وارد أخرى.");
        }

        if (operation.ImportDetails is not null && command.TerminalId.HasValue)
        {
            if (!await operationRepository.ActivePortTerminalExistsAsync(
                    command.TerminalId.Value,
                    operation.ImportDetails.PODId,
                    ct))
            {
                return Result.Failure<bool>(
                    "Selected terminal does not exist, is inactive, or does not belong to this operation's POD port.");
            }
        }

        operation.UpdateImportData(
            command.ShipmentNumber,
            command.CertificateNumber,
            command.InvoicesReceivedDate,
            command.RequiredOffloadingDate,
            command.RequiredOffloadingTime);

        if (command.ClearInvoicesReceivedDate)
            operation.UpdateInvoicesReceivedDate(null);

        if (operation.ImportDetails is not null)
        {
            if (command.TerminalId.HasValue)
            {
                operation.ImportDetails.UpdateTerminal(command.TerminalId.Value);
            }
            else if (command.ClearTerminal)
            {
                operation.ImportDetails.UpdateTerminal(null);
            }
        }

        operation.UpdateDuplicateCheckKey(null);

        foreach (var item in command.Containers)
        {
            var container = operation.Containers
                .First(x => x.Id == item.ContainerId);

            Guid? resolvedVehicleId = item.VehicleId;

            if (!string.IsNullOrWhiteSpace(item.CarNumber))
            {
                var cleanCar = item.CarNumber.Trim();
                if (newlyAddedVehicles.TryGetValue(cleanCar, out var tracked))
                {
                    resolvedVehicleId = tracked.Id;
                }
                else
                {
                    var existingVehicle = await vehicleRepository.GetByCarNumberAsync(cleanCar, ct);
                    if (existingVehicle is not null)
                    {
                        resolvedVehicleId = existingVehicle.Id;
                    }
                    else
                    {
                        var newVehicle = Vehicle.Create(cleanCar);
                        await vehicleRepository.AddAsync(newVehicle, ct);
                        newlyAddedVehicles[cleanCar] = newVehicle;
                        resolvedVehicleId = newVehicle.Id;
                    }
                }
            }

            container.UpdateImportData(
                item.ActualArrivalDate,
                item.ActualArrivalTime,
                item.GateOutDate,
                item.GateOutTime,
                item.ContainerType,
                item.ContainerNumber,
                item.TransporterId,
                resolvedVehicleId,
                item.DriverId ?? await typedDrivers.ResolveAsync(item.DriverName, item.DriverMobile, ct),
                item.CheckOutFromThePort,
                item.MissingDocs,
                item.MissingDocsReceivedDate,
                item.Destination,
                item.FreeTimeTill,
                item.DriverName,
                item.DriverMobile);

            if (item.TruckGroupId.HasValue)
                container.AssignTruckGroup(item.TruckGroupId.Value);

            container.ClearFields(item.ClearFields ?? []);
        }

        if (operation.LockedByUserId == userId)
        {
            operation.ReleaseLock();
        }

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(true);
    }
}
