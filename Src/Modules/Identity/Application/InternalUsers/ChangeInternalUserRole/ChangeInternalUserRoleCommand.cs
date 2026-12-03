using BuildingBlocks.Application;
using MediatR;

namespace Identity.Application.InternalUsers.ChangeInternalUserRole;

public sealed record ChangeInternalUserRoleCommand(
    Guid InternalUserId,
    Guid RoleId) : IRequest<Result>;
