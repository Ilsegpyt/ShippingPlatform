using BuildingBlocks.Application;
using MediatR;

namespace Identity.Application.Impersonation.EndImpersonation;

// AuditLogId is null when the browser tab does not know it (e.g. a tab opened during impersonation);
// then the open session of ImpersonatorUserId on CustomerId (the token's org_id) is ended.
public sealed record EndImpersonationCommand(
    Guid? AuditLogId,
    Guid ImpersonatorUserId,
    Guid? CustomerId = null)
    : IRequest<Result>;