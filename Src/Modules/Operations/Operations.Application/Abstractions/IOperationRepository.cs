using Operations.Domain.Entities;
using Operations.Domain.Enums;
using Operations.Application.Operations.SearchOperations;
using Operations.Domain.Entities.Fcl;

namespace Operations.Application.Abstractions;

public interface IOperationRepository
{
    Task AddAsync(
        Operation operation,
        CancellationToken cancellationToken = default);

    Task<bool> ShipmentNumberExistsAsync(
        string shipmentNumber,
        Guid? excludeOperationId = null,
        CancellationToken cancellationToken = default);

    Task<bool> MblNumberExistsAsync(
        string mblNumber,
        Guid? excludeOperationId = null,
        CancellationToken cancellationToken = default);

    Task<bool> BookingNumberExistsAsync(
        string bookingNumber,
        Guid? excludeOperationId = null,
        CancellationToken cancellationToken = default);

    Task<bool> DuplicateCheckKeyExistsAsync(
        OperationType operationType,
        string duplicateCheckKey,
        Guid excludeOperationId,
        CancellationToken cancellationToken = default);

    Task<Operation?> GetByIdForUpdateAsync(
        Guid operationId,
        CancellationToken cancellationToken = default);

    Task<Operation?> GetByIdWithDetailsAsync(
        Guid operationId,
        CancellationToken cancellationToken = default);

    /// <summary>Status history of an operation (deleted ones included), newest first; null if the operation does not exist.</summary>
    Task<IReadOnlyList<Operations.GetOperationStatusAudits.OperationStatusAuditDto>?> GetStatusAuditsAsync(
        Guid operationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Operation>> GetAllWithDetailsAsync(
        bool onlyActive = false,
        CancellationToken cancellationToken = default);

    Task<OperationsCountsDto> GetCountsAsync(
        CancellationToken cancellationToken = default);

    Task<PagedOperationsResult> GetPagedOperationsAsync(
        OperationQueryParams queryParams,
        CancellationToken cancellationToken = default);

    // Distinct values that exist on FCL operations of one tab, for rule and archive dropdowns.
    Task<FclFilterOptionsResult> GetFclFilterOptionsAsync(
        string? operationType,
        string? status,
        bool onlyActive,
        bool isDeleted,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Operation>> GetDeliveredWithDetailsAsync(
        OperationType? operationType,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Operation>> GetDeletedWithDetailsAsync(
        CancellationToken cancellationToken = default);

    Task<OperationSearchPage> SearchWithDetailsAsync(
        AdvancedOperationsSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Operation>> SearchForExportAsync(
        AdvancedOperationsSearchRequest request,
        IReadOnlyCollection<Guid>? operationIds,
        DateTime? createdFromUtc,
        DateTime? createdToUtc,
        CancellationToken cancellationToken = default);

    // Foreign-Key existence validations for Operation Creation & Updates
    Task<bool> ActiveShippingLineExistsAsync(
        Guid shippingLineId,
        CancellationToken cancellationToken = default);

    Task<bool> ActivePortExistsAsync(
        Guid portId,
        CancellationToken cancellationToken = default);

    Task<bool> ActivePortTerminalExistsAsync(
        Guid terminalId,
        Guid? portId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ActiveTransporterExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ActiveDriverExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ActiveVehicleExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<OperationContainer?> GetContainerByIdAsync(
        Guid containerId,
        CancellationToken cancellationToken = default);

    Task AddContainerUpdateAsync(
        ContainerUpdate update,
        CancellationToken cancellationToken = default);
}
