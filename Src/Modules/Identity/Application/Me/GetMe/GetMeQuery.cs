using BuildingBlocks.Application;
using MediatR;

namespace Identity.Application.Me.GetMe;

// ImpersonatedCustomerId is set only for an impersonation token (its org_id claim).
public sealed record GetMeQuery(Guid UserId, Guid? ImpersonatedCustomerId = null)
    : IRequest<Result<MeResponse>>;

public sealed record MeResponse(
    Guid UserId,
    Guid ProfileId,
    string TokenType,
    Guid? OrganizationId,
    string Name,
    string Email,
    string? Phone,
    string? CompanyName,
    string? RoleName,
    IReadOnlyCollection<string> Permissions);