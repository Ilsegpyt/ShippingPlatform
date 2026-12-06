using BuildingBlocks.Application;
using MediatR;
using Operations.Application.Abstractions;

namespace Operations.Application.Operations.GetOperationStatusAudits;

public sealed class GetOperationStatusAuditsQueryHandler(
    IOperationRepository repository)
    : IRequestHandler<GetOperationStatusAuditsQuery, Result<IReadOnlyList<OperationStatusAuditDto>>>
{
    public async Task<Result<IReadOnlyList<OperationStatusAuditDto>>> Handle(
        GetOperationStatusAuditsQuery query,
        CancellationToken cancellationToken)
    {
        var audits = await repository.GetStatusAuditsAsync(
            query.OperationId,
            cancellationToken);

        return audits is null
            ? Result.Failure<IReadOnlyList<OperationStatusAuditDto>>("Operation not found.")
            : Result.Success(audits);
    }
}
