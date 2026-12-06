using BuildingBlocks.Application;
using MediatR;

namespace Operations.Application.Operations.GetOperationStatusAudits;

/// <summary>Status history (Open / Delivered changes) of one FCL operation, newest first.</summary>
public sealed record GetOperationStatusAuditsQuery(Guid OperationId)
    : IRequest<Result<IReadOnlyList<OperationStatusAuditDto>>>;

public sealed record OperationStatusAuditDto(
    long Id,
    Guid OperationId,
    string BeforeStatus,
    string AfterStatus,
    string UserId,
    string? UserName,
    DateTime AtUtc);
