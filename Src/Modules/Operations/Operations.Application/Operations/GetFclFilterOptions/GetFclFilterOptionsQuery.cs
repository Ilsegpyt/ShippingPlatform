using BuildingBlocks.Application;
using Customers.Contracts;
using MediatR;
using Operations.Application.Abstractions;

namespace Operations.Application.Operations.GetFclFilterOptions;

// Values that exist on FCL operations of one tab, scoped like GET /api/operations
// (operationType, status, onlyActive, isDeleted). No cascading between dropdowns.
public sealed record GetFclFilterOptionsQuery(
    string? OperationType = null,
    string? Status = null,
    bool OnlyActive = false,
    bool IsDeleted = false) : IRequest<Result<FclFilterOptionsDto>>;

public sealed record FclFilterOptionsDto(
    IReadOnlyList<FclFilterOption> Clients,
    IReadOnlyList<FclFilterOption> Lines,
    IReadOnlyList<FclFilterOption> Ports,
    IReadOnlyList<FclFilterOption> Terminals,
    IReadOnlyList<FclFilterOption> Transporters,
    IReadOnlyList<string> Destinations,
    IReadOnlyList<string> ContainerTypes,
    IReadOnlyList<string> ClearanceTypes,
    IReadOnlyList<string> Customs,
    IReadOnlyList<string> Users);

public sealed class GetFclFilterOptionsQueryHandler(
    IOperationRepository repository,
    ICustomerQueries customerQueries)
    : IRequestHandler<GetFclFilterOptionsQuery, Result<FclFilterOptionsDto>>
{
    public async Task<Result<FclFilterOptionsDto>> Handle(
        GetFclFilterOptionsQuery query,
        CancellationToken ct)
    {
        var o = await repository.GetFclFilterOptionsAsync(
            query.OperationType,
            query.Status,
            query.OnlyActive,
            query.IsDeleted,
            ct);

        // Client names come from the Customers module; ids without a customer row are skipped.
        var customers = o.ClientIds.Count == 0
            ? []
            : await customerQueries.GetByIdsAsync(o.ClientIds, ct);
        var clients = customers
            .Select(c => new FclFilterOption(c.CustomerId, c.CompanyName))
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Result.Success(new FclFilterOptionsDto(
            clients,
            o.Lines,
            o.Ports,
            o.Terminals,
            o.Transporters,
            o.Destinations,
            o.ContainerTypes,
            o.ClearanceTypes,
            o.Customs,
            o.Users));
    }
}
