using Microsoft.EntityFrameworkCore;
using Operations.Application.Abstractions;
using Operations.Domain.Common;
using Operations.Domain.Enums;
using Operations.Application.Operations.SearchOperations;
using Operations.Domain.Entities.Fcl;

namespace Operations.Infrastructure.Persistence.Repositories;

public sealed class OperationRepository(
    OperationsDbContext dbContext)
    : IOperationRepository
{
    public async Task AddAsync(
        Operation operation,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Operations.AddAsync(operation, cancellationToken);
    }

    public Task<bool> ShipmentNumberExistsAsync(
        string shipmentNumber,
        Guid? excludeOperationId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = IdentifierNormalizer.Normalize(shipmentNumber);
        if (string.IsNullOrWhiteSpace(normalized))
            return Task.FromResult(false);

        return dbContext.Operations.AnyAsync(
            x => !x.IsDeleted &&
                 x.ShipmentNumber == normalized &&
                 (!excludeOperationId.HasValue || x.Id != excludeOperationId.Value),
            cancellationToken);
    }

    public Task<bool> MblNumberExistsAsync(
        string mblNumber,
        Guid? excludeOperationId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = IdentifierNormalizer.Normalize(mblNumber);
        if (string.IsNullOrWhiteSpace(normalized))
            return Task.FromResult(false);

        return dbContext.Operations.AnyAsync(
            x => !x.IsDeleted &&
                 x.OperationType == OperationType.Import &&
                 x.ImportDetails != null &&
                 x.ImportDetails.MBLNumber == normalized &&
                 (!excludeOperationId.HasValue || x.Id != excludeOperationId.Value),
            cancellationToken);
    }

    public Task<bool> BookingNumberExistsAsync(
        string bookingNumber,
        Guid? excludeOperationId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = IdentifierNormalizer.Normalize(bookingNumber);
        if (string.IsNullOrWhiteSpace(normalized))
            return Task.FromResult(false);

        return dbContext.Operations.AnyAsync(
            x => !x.IsDeleted &&
                 x.OperationType == OperationType.Export &&
                 x.ExportDetails != null &&
                 x.ExportDetails.BookingNumber == normalized &&
                 (!excludeOperationId.HasValue || x.Id != excludeOperationId.Value),
            cancellationToken);
    }

    public Task<bool> DuplicateCheckKeyExistsAsync(
        Operations.Domain.Enums.OperationType operationType,
        string duplicateCheckKey,
        Guid excludeOperationId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Operations.AnyAsync(
            x => x.OperationType == operationType &&
                 x.DuplicateCheckKey == duplicateCheckKey &&
                 x.Id != excludeOperationId,
            cancellationToken);
    }

    public Task<Operation?> GetByIdForUpdateAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Operations
            .Include(x => x.ImportDetails)
            .Include(x => x.ExportDetails)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Updates)
            .FirstOrDefaultAsync(x => x.Id == operationId, cancellationToken);
    }

    public Task<Operation?> GetByIdWithDetailsAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Operations
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POW)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Transporter)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Driver)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Vehicle)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Updates)
            .FirstOrDefaultAsync(x => x.Id == operationId, cancellationToken);
    }


    public async Task<IReadOnlyList<Operation>> GetDeliveredWithDetailsAsync(
        OperationType? operationType,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Operations
            .AsNoTracking()
            .AsSplitQuery()
            .Where(x => x.Status == OperationStatus.Delivered);

        if (operationType.HasValue)
            query = query.Where(x => x.OperationType == operationType.Value);

        return await query
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POW)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Transporter)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Driver)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Vehicle)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Updates)
            .OrderByDescending(x => x.DeliveredAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Operation>> GetDeletedWithDetailsAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsSplitQuery()
            .Where(x => x.IsDeleted)
            .OrderByDescending(x => x.DeletedAtUtc)
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POW)
            .Include(x => x.Containers)
            .ToListAsync(cancellationToken);
    }


    public async Task<OperationSearchPage> SearchWithDetailsAsync(
        AdvancedOperationsSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Operations
            .AsNoTracking()
            .AsSplitQuery()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.OperationType))
        {
            if (!Enum.TryParse<OperationType>(request.OperationType, true, out var operationType))
                throw new ArgumentException("Invalid operation type. Use Import or Export.");

            query = query.Where(x => x.OperationType == operationType);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!Enum.TryParse<OperationStatus>(request.Status, true, out var status))
                throw new ArgumentException("Invalid status.");

            query = query.Where(x => x.Status == status);
        }

        query = AdvancedOperationQueryBuilder.Apply(
            query, request.Rules, request.SortBy, request.SortDirection);

        var totalCount = await query.CountAsync(cancellationToken);
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POW)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Transporter)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Driver)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Vehicle)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Updates)
            .ToListAsync(cancellationToken);

        return new OperationSearchPage(items, totalCount);
    }

    public async Task<IReadOnlyList<Operation>> SearchForExportAsync(
        AdvancedOperationsSearchRequest request,
        IReadOnlyCollection<Guid>? operationIds,
        DateTime? createdFromUtc,
        DateTime? createdToUtc,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Operations
            .AsNoTracking()
            .AsSplitQuery()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.OperationType))
        {
            if (!Enum.TryParse<OperationType>(request.OperationType, true, out var operationType))
                throw new ArgumentException("Invalid operation type. Use Import or Export.");
            query = query.Where(x => x.OperationType == operationType);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!Enum.TryParse<OperationStatus>(request.Status, true, out var status))
                throw new ArgumentException("Invalid status.");
            query = query.Where(x => x.Status == status);
        }

        if (operationIds is { Count: > 0 })
            query = query.Where(x => operationIds.Contains(x.Id));

        if (createdFromUtc.HasValue)
            query = query.Where(x => x.CreatedAtUtc >= createdFromUtc.Value);

        if (createdToUtc.HasValue)
            query = query.Where(x => x.CreatedAtUtc < createdToUtc.Value);

        query = AdvancedOperationQueryBuilder.Apply(
            query, request.Rules, request.SortBy, request.SortDirection);

        return await query
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails).ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails).ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails).ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails).ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails).ThenInclude(x => x!.POD).Include(x => x.ExportDetails).ThenInclude(x => x!.POW)
            .Include(x => x.Containers).ThenInclude(x => x.Transporter)
            .Include(x => x.Containers).ThenInclude(x => x.Driver)
            .Include(x => x.Containers).ThenInclude(x => x.Vehicle)
            .Include(x => x.Containers).ThenInclude(x => x.Updates)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Operation>> GetAllWithDetailsAsync(
        bool onlyActive = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Operations
            .AsNoTracking()
            .AsSplitQuery()
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(x => x.Status != OperationStatus.Delivered);
        }

        return await query
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POW)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Transporter)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Driver)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Vehicle)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Updates)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Application.Operations.GetOperationStatusAudits.OperationStatusAuditDto>?> GetStatusAuditsAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        // Deleted operations keep their history (Inactive archive), so the soft-delete filter is skipped here.
        var operation = await dbContext.Operations
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(x => x.Id == operationId)
            .Select(x => new { x.CreatedByUserId, x.CreatedByName, x.DeliveredByUserId, x.DeliveredByName })
            .FirstOrDefaultAsync(cancellationToken);

        if (operation is null)
            return null;

        var audits = await dbContext.OperationStatusAudits
            .AsNoTracking()
            .Where(a => a.OperationId == operationId)
            .OrderByDescending(a => a.AtUtc)
            .ThenByDescending(a => a.Id)
            .Select(a => new { a.Id, a.OperationId, a.BeforeStatus, a.AfterStatus, a.UserId, a.AtUtc })
            .ToListAsync(cancellationToken);

        // Same name resolution as the FTL status-audits endpoint: known names from the operation, else the user id.
        return audits
            .Select(a => new Application.Operations.GetOperationStatusAudits.OperationStatusAuditDto(
                a.Id,
                a.OperationId,
                a.BeforeStatus.ToString(),
                a.AfterStatus.ToString(),
                a.UserId,
                a.UserId == operation.CreatedByUserId
                    ? operation.CreatedByName
                    : (a.UserId == operation.DeliveredByUserId && !string.IsNullOrWhiteSpace(operation.DeliveredByName)
                        ? operation.DeliveredByName
                        : null),
                a.AtUtc))
            .ToList();
    }

    public async Task<OperationsCountsDto> GetCountsAsync(
        CancellationToken cancellationToken = default)
    {
        var activeImport = await dbContext.Operations.CountAsync(
            x => !x.IsDeleted && x.Status != OperationStatus.Delivered && x.OperationType == OperationType.Import,
            cancellationToken);

        var activeExport = await dbContext.Operations.CountAsync(
            x => !x.IsDeleted && x.Status != OperationStatus.Delivered && x.OperationType == OperationType.Export,
            cancellationToken);

        var delivered = await dbContext.Operations.CountAsync(
            x => !x.IsDeleted && x.Status == OperationStatus.Delivered,
            cancellationToken);

        var inactive = await dbContext.Operations.IgnoreQueryFilters().CountAsync(
            x => x.IsDeleted,
            cancellationToken);

        return new OperationsCountsDto(activeImport, activeExport, delivered, inactive);
    }

    public async Task<PagedOperationsResult> GetPagedOperationsAsync(
        OperationQueryParams queryParams,
        CancellationToken cancellationToken = default)
    {
        var query = queryParams.IsDeleted
            ? dbContext.Operations.IgnoreQueryFilters().AsNoTracking().AsSplitQuery().Where(x => x.IsDeleted)
            : dbContext.Operations.AsNoTracking().AsSplitQuery().Where(x => !x.IsDeleted);

        if (queryParams.OnlyActive)
        {
            query = query.Where(x => x.Status != OperationStatus.Delivered);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.OperationType) &&
            Enum.TryParse<OperationType>(queryParams.OperationType, true, out var opType))
        {
            query = query.Where(x => x.OperationType == opType);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.Status) &&
            Enum.TryParse<OperationStatus>(queryParams.Status, true, out var st))
        {
            query = query.Where(x => x.Status == st);
        }

        // 1. Client filter (by GUID or name)
        if (!string.IsNullOrWhiteSpace(queryParams.Client))
        {
            var cVal = queryParams.Client.Trim();
            if (Guid.TryParse(cVal, out var cGuid))
            {
                query = query.Where(x => x.ClientId == cGuid);
            }
            else if (queryParams.MatchingFilterClientIds is { Count: > 0 } cIds)
            {
                query = query.Where(x => cIds.Contains(x.ClientId));
            }
            else
            {
                query = query.Where(x => false);
            }
        }

        // 2. Shipping Line filter (by GUID or name/abbreviation)
        if (!string.IsNullOrWhiteSpace(queryParams.Line))
        {
            var lVal = queryParams.Line.Trim();
            if (Guid.TryParse(lVal, out var lGuid))
            {
                query = query.Where(x => x.ShippingLineId == lGuid);
            }
            else
            {
                query = query.Where(x =>
                    (x.ShippingLine != null && EF.Functions.Like(x.ShippingLine.Name, $"%{lVal}%")) ||
                    (x.ShippingLine != null && x.ShippingLine.Abbreviation != null && EF.Functions.Like(x.ShippingLine.Abbreviation, $"%{lVal}%"))
                );
            }
        }

        // 3. Port filter (by GUID or name)
        if (!string.IsNullOrWhiteSpace(queryParams.Port))
        {
            var pVal = queryParams.Port.Trim();
            if (Guid.TryParse(pVal, out var pGuid))
            {
                query = query.Where(x =>
                    (x.ImportDetails != null && x.ImportDetails.PODId == pGuid) ||
                    (x.ExportDetails != null && (x.ExportDetails.POLId == pGuid || x.ExportDetails.PODId == pGuid || x.ExportDetails.POWId == pGuid))
                );
            }
            else
            {
                query = query.Where(x =>
                    (x.ImportDetails != null && x.ImportDetails.POD != null && EF.Functions.Like(x.ImportDetails.POD.Name, $"%{pVal}%")) ||
                    (x.ExportDetails != null && x.ExportDetails.POL != null && EF.Functions.Like(x.ExportDetails.POL.Name, $"%{pVal}%")) ||
                    (x.ExportDetails != null && x.ExportDetails.POD != null && EF.Functions.Like(x.ExportDetails.POD.Name, $"%{pVal}%")) ||
                    (x.ExportDetails != null && x.ExportDetails.POW != null && EF.Functions.Like(x.ExportDetails.POW.Name, $"%{pVal}%"))
                );
            }
        }

        // 4. Transporter filter (by GUID or name)
        if (!string.IsNullOrWhiteSpace(queryParams.Transporter))
        {
            var tVal = queryParams.Transporter.Trim();
            if (Guid.TryParse(tVal, out var tGuid))
            {
                query = query.Where(x => x.Containers.Any(c => c.TransporterId == tGuid));
            }
            else
            {
                query = query.Where(x => x.Containers.Any(c => c.Transporter != null && EF.Functions.Like(c.Transporter.Name, $"%{tVal}%")));
            }
        }

        // 5. Container Type filter
        if (!string.IsNullOrWhiteSpace(queryParams.ContainerType) &&
            Enum.TryParse<ContainerType>(queryParams.ContainerType.Trim(), ignoreCase: true, out var cntrEnum))
        {
            query = query.Where(x => x.Containers.Any(c => c.ContainerType == cntrEnum));
        }

        // 6. Destination filter
        if (!string.IsNullOrWhiteSpace(queryParams.Destination))
        {
            var dest = queryParams.Destination.Trim();
            query = query.Where(x => x.Containers.Any(c => c.Destination != null && EF.Functions.Like(c.Destination, $"%{dest}%")));
        }

        // 7. Clearance Type filter (CERT / BOSLA)
        if (!string.IsNullOrWhiteSpace(queryParams.ClearanceType) &&
            Enum.TryParse<ClearanceType>(queryParams.ClearanceType.Trim(), ignoreCase: true, out var clrEnum))
        {
            query = query.Where(x => x.ExportDetails != null && x.ExportDetails.ClearanceType == clrEnum);
        }

        // 8. Missing Docs filter ("yes" / "no")
        // An active missing doc requires: MissingDocs has actual text (not just dashes/empty) AND MissingDocsReceivedDate is null
        if (!string.IsNullOrWhiteSpace(queryParams.MissingDocs))
        {
            var md = queryParams.MissingDocs.Trim().ToLowerInvariant();
            if (md == "yes")
            {
                query = query.Where(x => x.Containers.Any(c =>
                    c.MissingDocs != null &&
                    c.MissingDocs.Replace("-", "").Replace("—", "").Trim() != "" &&
                    c.MissingDocsReceivedDate == null));
            }
            else if (md == "no")
            {
                query = query.Where(x => x.Containers.All(c =>
                    c.MissingDocs == null ||
                    c.MissingDocs.Replace("-", "").Replace("—", "").Trim() == "" ||
                    c.MissingDocsReceivedDate != null));
            }
        }

        // 9. Created By / Inactive By filter
        if (!string.IsNullOrWhiteSpace(queryParams.CreatedBy))
        {
            var cb = queryParams.CreatedBy.Trim();
            if (queryParams.IsDeleted)
            {
                query = query.Where(x =>
                    x.DeletedByName != null && x.DeletedByName != ""
                        ? EF.Functions.Like(x.DeletedByName, $"%{cb}%")
                        : (x.CreatedByName != null && EF.Functions.Like(x.CreatedByName, $"%{cb}%")));
            }
            else
            {
                query = query.Where(x => x.CreatedByName != null && EF.Functions.Like(x.CreatedByName, $"%{cb}%"));
            }
        }

        // 10. Customs filter
        if (!string.IsNullOrWhiteSpace(queryParams.Customs))
        {
            var cust = queryParams.Customs.Trim();
            query = query.Where(x => x.ExportDetails != null && x.ExportDetails.Customs != null && EF.Functions.Like(x.ExportDetails.Customs, $"%{cust}%"));
        }

        // 11. Date range filter
        if (!string.IsNullOrWhiteSpace(queryParams.DateFrom) || !string.IsNullOrWhiteSpace(queryParams.DateTo))
        {
            var hasFrom = DateOnly.TryParse(queryParams.DateFrom, out var dFrom);
            var hasTo = DateOnly.TryParse(queryParams.DateTo, out var dTo);
            var dtFromUtc = hasFrom ? dFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) : DateTime.MinValue;
            var dtToUtcExclusive = hasTo ? dTo.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) : DateTime.MaxValue;

            var dType = queryParams.DateType?.Trim().ToLowerInvariant() ?? "created";
            switch (dType)
            {
                case "created":
                    if (hasFrom) query = query.Where(x => x.CreatedAtUtc >= dtFromUtc);
                    if (hasTo) query = query.Where(x => x.CreatedAtUtc < dtToUtcExclusive);
                    break;
                case "reqdate":
                    query = query.Where(x =>
                        (x.ImportDetails != null && (!hasFrom || x.ImportDetails.RequiredOffloadingDate >= dFrom) && (!hasTo || x.ImportDetails.RequiredOffloadingDate <= dTo)) ||
                        x.Containers.Any(c => (!hasFrom || c.RequiredLoadingDate >= dFrom) && (!hasTo || c.RequiredLoadingDate <= dTo)));
                    break;
                case "arrdate":
                    query = query.Where(x => x.Containers.Any(c => (!hasFrom || c.ActualArrivalDate >= dFrom) && (!hasTo || c.ActualArrivalDate <= dTo)));
                    break;
                case "gateout":
                    query = query.Where(x => x.Containers.Any(c => (!hasFrom || c.GateOutDate >= dFrom) && (!hasTo || c.GateOutDate <= dTo)));
                    break;
                case "freeorcut":
                    query = query.Where(x =>
                        (x.ExportDetails != null && (!hasFrom || x.ExportDetails.CutOffDate >= dFrom) && (!hasTo || x.ExportDetails.CutOffDate <= dTo)) ||
                        x.Containers.Any(c => (!hasFrom || c.FreeTimeTill >= dFrom) && (!hasTo || c.FreeTimeTill <= dTo)));
                    break;
                case "delivered":
                    if (hasFrom) query = query.Where(x => x.DeliveredAtUtc >= dtFromUtc);
                    if (hasTo) query = query.Where(x => x.DeliveredAtUtc < dtToUtcExclusive);
                    break;
                case "checkout":
                    query = query.Where(x => x.Containers.Any(c => (!hasFrom || c.CheckOutFromThePort >= dtFromUtc) && (!hasTo || c.CheckOutFromThePort < dtToUtcExclusive)));
                    break;
                case "invrcv":
                    if (hasFrom) query = query.Where(x => x.InvoicesReceivedDate >= dtFromUtc);
                    if (hasTo) query = query.Where(x => x.InvoicesReceivedDate < dtToUtcExclusive);
                    break;
                case "inactive":
                    if (hasFrom) query = query.Where(x => (x.DeletedAtUtc ?? x.CreatedAtUtc) >= dtFromUtc);
                    if (hasTo) query = query.Where(x => (x.DeletedAtUtc ?? x.CreatedAtUtc) < dtToUtcExclusive);
                    break;
                case "missrcv":
                    query = query.Where(x => x.Containers.Any(c => (!hasFrom || c.MissingDocsReceivedDate >= dFrom) && (!hasTo || c.MissingDocsReceivedDate <= dTo)));
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(queryParams.Search))
        {
            var term = queryParams.Search.Trim();
            var idTerm = IdentifierNormalizer.Normalize(term) ?? term;
            var hasRawTerm = !string.Equals(idTerm, term, StringComparison.Ordinal);
            var clientIds = queryParams.MatchingClientIds ?? [];

            query = query.Where(x =>
                (clientIds.Count > 0 && clientIds.Contains(x.ClientId)) ||
                (x.ShipmentNumber != null && (EF.Functions.Like(x.ShipmentNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ShipmentNumber, $"%{term}%")))) ||
                (x.CertificateNumber != null && (EF.Functions.Like(x.CertificateNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.CertificateNumber, $"%{term}%")))) ||
                (x.CreatedByName != null && EF.Functions.Like(x.CreatedByName, $"%{term}%")) ||
                (x.ShippingLine != null && EF.Functions.Like(x.ShippingLine.Name, $"%{term}%")) ||
                (x.ShippingLine != null && x.ShippingLine.Abbreviation != null && EF.Functions.Like(x.ShippingLine.Abbreviation, $"%{term}%")) ||
                (x.ImportDetails != null && (EF.Functions.Like(x.ImportDetails.MBLNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ImportDetails.MBLNumber, $"%{term}%")))) ||
                (x.ImportDetails != null && x.ImportDetails.Terminal != null && (EF.Functions.Like(x.ImportDetails.Terminal.Name, $"%{term}%") || (x.ImportDetails.Terminal.Code != null && EF.Functions.Like(x.ImportDetails.Terminal.Code, $"%{term}%")))) ||
                (x.ExportDetails != null && (EF.Functions.Like(x.ExportDetails.BookingNumber, $"%{idTerm}%") || (hasRawTerm && EF.Functions.Like(x.ExportDetails.BookingNumber, $"%{term}%")))) ||
                (x.ExportDetails != null && x.ExportDetails.Terminal != null && (EF.Functions.Like(x.ExportDetails.Terminal.Name, $"%{term}%") || (x.ExportDetails.Terminal.Code != null && EF.Functions.Like(x.ExportDetails.Terminal.Code, $"%{term}%")))) ||
                (x.ExportDetails != null && x.ExportDetails.Customs != null && EF.Functions.Like(x.ExportDetails.Customs, $"%{term}%")) ||
                x.Containers.Any(c =>
                    (c.ContainerNumber != null && EF.Functions.Like(c.ContainerNumber, $"%{term}%")) ||
                    (c.Destination != null && EF.Functions.Like(c.Destination, $"%{term}%")) ||
                    (c.DriverName != null && EF.Functions.Like(c.DriverName, $"%{term}%")) ||
                    (c.DriverMobile != null && EF.Functions.Like(c.DriverMobile, $"%{term}%")) ||
                    (c.Driver != null && EF.Functions.Like(c.Driver.Name, $"%{term}%")) ||
                    (c.Driver != null && c.Driver.MobileNumber != null && EF.Functions.Like(c.Driver.MobileNumber, $"%{term}%")) ||
                    (c.Vehicle != null && c.Vehicle.CarNumber != null && EF.Functions.Like(c.Vehicle.CarNumber, $"%{term}%")) ||
                    (c.Transporter != null && EF.Functions.Like(c.Transporter.Name, $"%{term}%"))
                )
            );
        }

        // 12. Multi-rule filter (AND / OR / NOT), on top of the filters above (all combine with AND).
        var rulesPredicate = FclOperationQueryRules.BuildRulesPredicate(queryParams.RulesJson);
        if (rulesPredicate is not null)
        {
            query = query.Where(rulesPredicate);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalContainers = await query.SelectMany(x => x.Containers).CountAsync(cancellationToken);

        var page = Math.Max(1, queryParams.Page);
        var pageSize = Math.Clamp(queryParams.PageSize, 1, 500);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        // Sorted in SQL over all pages before Skip / Take (default: newest first / newest deactivated first).
        var orderedQuery = FclOperationQueryRules.ApplySort(query, queryParams.SortBy, queryParams.SortDirection, queryParams.IsDeleted);

        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(x => x.ShippingLine)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ImportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POL)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.Terminal)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POD)
            .Include(x => x.ExportDetails)
                .ThenInclude(x => x!.POW)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Transporter)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Driver)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Vehicle)
            .Include(x => x.Containers)
                .ThenInclude(x => x.Updates)
            .ToListAsync(cancellationToken);

        return new PagedOperationsResult(items, totalCount, totalContainers, page, pageSize, totalPages);
    }


    public Task<bool> ActiveShippingLineExistsAsync(
        Guid shippingLineId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.ShippingLines.AnyAsync(
            x => x.Id == shippingLineId && x.IsActive,
            cancellationToken);
    }

    public Task<bool> ActivePortExistsAsync(
        Guid portId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Ports.AnyAsync(
            x => x.Id == portId && x.IsActive,
            cancellationToken);
    }

    public Task<bool> ActivePortTerminalExistsAsync(
        Guid terminalId,
        Guid? portId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.PortTerminals.AnyAsync(
            x => x.Id == terminalId &&
                 x.IsActive &&
                 !x.IsDeleted &&
                 (!portId.HasValue || x.PortId == portId.Value),
            cancellationToken);
    }
    public Task<bool> ActiveTransporterExistsAsync(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        return dbContext.Transporters.AnyAsync(
            x => x.Id == id && x.IsActive,
            cancellationToken);
    }

    public Task<bool> ActiveDriverExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Drivers.AnyAsync(
            x => x.Id == id && x.IsActive,
            cancellationToken);
    }

    public Task<bool> ActiveVehicleExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles.AnyAsync(
            x => x.Id == id && x.IsActive,
            cancellationToken);
    }

    public Task<OperationContainer?> GetContainerByIdAsync(
        Guid containerId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.OperationContainers
            .Include(x => x.Updates)
            .FirstOrDefaultAsync(x => x.Id == containerId, cancellationToken);
    }

    public async Task AddContainerUpdateAsync(
        ContainerUpdate update,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ContainerUpdates.AddAsync(update, cancellationToken);
    }

    public async Task<FclFilterOptionsResult> GetFclFilterOptionsAsync(
        string? operationType,
        string? status,
        bool onlyActive,
        bool isDeleted,
        CancellationToken cancellationToken = default)
    {
        // Same scope as GetPagedOperationsAsync, so every value shown exists in the tab.
        var query = isDeleted
            ? dbContext.Operations.IgnoreQueryFilters().AsNoTracking().Where(x => x.IsDeleted)
            : dbContext.Operations.AsNoTracking().Where(x => !x.IsDeleted);

        if (onlyActive)
            query = query.Where(x => x.Status != OperationStatus.Delivered);

        if (!string.IsNullOrWhiteSpace(operationType) &&
            Enum.TryParse<OperationType>(operationType, true, out var opType))
            query = query.Where(x => x.OperationType == opType);

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<OperationStatus>(status, true, out var st))
            query = query.Where(x => x.Status == st);

        var ct = cancellationToken;

        // Sequential: one DbContext cannot run queries in parallel.
        var clientIds = await query.Select(x => x.ClientId).Distinct().ToListAsync(ct);

        var lines = await query
            .Select(x => new { Id = x.ShippingLineId, x.ShippingLine.Name })
            .Distinct()
            .ToListAsync(ct);

        var ports = new List<FclFilterOption>();
        ports.AddRange((await query.Where(x => x.ImportDetails != null)
            .Select(x => new { Id = x.ImportDetails!.PODId, x.ImportDetails.POD.Name }).Distinct().ToListAsync(ct))
            .Select(p => new FclFilterOption(p.Id, p.Name)));
        ports.AddRange((await query.Where(x => x.ExportDetails != null)
            .Select(x => new { Id = x.ExportDetails!.POLId, x.ExportDetails.POL.Name }).Distinct().ToListAsync(ct))
            .Select(p => new FclFilterOption(p.Id, p.Name)));
        ports.AddRange((await query.Where(x => x.ExportDetails != null && x.ExportDetails.PODId != null)
            .Select(x => new { Id = x.ExportDetails!.PODId!.Value, x.ExportDetails.POD!.Name }).Distinct().ToListAsync(ct))
            .Select(p => new FclFilterOption(p.Id, p.Name)));
        ports.AddRange((await query.Where(x => x.ExportDetails != null && x.ExportDetails.POWId != null)
            .Select(x => new { Id = x.ExportDetails!.POWId!.Value, x.ExportDetails.POW!.Name }).Distinct().ToListAsync(ct))
            .Select(p => new FclFilterOption(p.Id, p.Name)));

        var terminals = new List<FclFilterOption>();
        terminals.AddRange((await query.Where(x => x.ImportDetails != null && x.ImportDetails.TerminalId != null)
            .Select(x => new { Id = x.ImportDetails!.TerminalId!.Value, x.ImportDetails.Terminal!.Name }).Distinct().ToListAsync(ct))
            .Select(p => new FclFilterOption(p.Id, p.Name)));
        terminals.AddRange((await query.Where(x => x.ExportDetails != null && x.ExportDetails.TerminalId != null)
            .Select(x => new { Id = x.ExportDetails!.TerminalId!.Value, x.ExportDetails.Terminal!.Name }).Distinct().ToListAsync(ct))
            .Select(p => new FclFilterOption(p.Id, p.Name)));

        var transporters = await query
            .SelectMany(x => x.Containers)
            .Where(c => c.TransporterId != null)
            .Select(c => new { Id = c.TransporterId!.Value, c.Transporter!.Name })
            .Distinct()
            .ToListAsync(ct);

        var destinations = await DistinctText(query.SelectMany(x => x.Containers).Select(c => c.Destination), ct);

        var containerTypes = (await query
                .SelectMany(x => x.Containers)
                .Where(c => c.ContainerType != null)
                .Select(c => c.ContainerType!.Value)
                .Distinct()
                .ToListAsync(ct))
            .Select(v => v.ToString())
            .OrderBy(v => v)
            .ToList();

        var clearanceTypes = (await query
                .Where(x => x.ExportDetails != null)
                .Select(x => x.ExportDetails!.ClearanceType)
                .Distinct()
                .ToListAsync(ct))
            .Select(v => v.ToString())
            .OrderBy(v => v)
            .ToList();

        var customs = await DistinctText(query.Where(x => x.ExportDetails != null).Select(x => x.ExportDetails!.Customs), ct);

        // Inactive archive: who deactivated it (else who created it); other tabs: who created it.
        var users = isDeleted
            ? await DistinctText(query.Select(x => x.DeletedByName != null && x.DeletedByName != "" ? x.DeletedByName : x.CreatedByName), ct)
            : await DistinctText(query.Select(x => (string?)x.CreatedByName), ct);

        static IReadOnlyList<FclFilterOption> ById(IEnumerable<FclFilterOption> items) =>
            items.GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

        return new FclFilterOptionsResult(
            clientIds,
            ById(lines.Select(x => new FclFilterOption(x.Id, x.Name))),
            ById(ports),
            ById(terminals),
            ById(transporters.Select(x => new FclFilterOption(x.Id, x.Name))),
            destinations,
            containerTypes,
            clearanceTypes,
            customs,
            users);
    }

    private static async Task<IReadOnlyList<string>> DistinctText(IQueryable<string?> values, CancellationToken ct) =>
        await values
            .Where(v => v != null && v.Trim() != "")
            .Select(v => v!.Trim())
            .Distinct()
            .OrderBy(v => v)
            .ToListAsync(ct);
}