using BuildingBlocks.Application;
using Identity.Application.Abstractions;
using Identity.Application.Roles;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using MediatR;

namespace Identity.Application.InternalUsers.ChangeInternalUserRole;

public sealed class ChangeInternalUserRoleCommandHandler(
    IInternalUserRepository internalUsers,
    IRoleRepository roles,
    IAccountManagerAssignmentRepository accountManagerAssignments,
    IIdentityUnitOfWork identityUnitOfWork)
    : IRequestHandler<ChangeInternalUserRoleCommand, Result>
{
    public async Task<Result> Handle(
        ChangeInternalUserRoleCommand request,
        CancellationToken ct)
    {
        var internalUser = await internalUsers.GetByIdAsync(request.InternalUserId, ct);

        if (internalUser is null)
            return Result.Failure("Internal user not found.");

        if (internalUser.RoleId == request.RoleId)
            return Result.Success();

        var targetRole = await roles.GetByIdAsync(request.RoleId, ct);

        if (targetRole is null)
            return Result.Failure("Role not found.");

        if (targetRole.Status != RoleStatus.Active)
            return Result.Failure("Cannot assign an inactive role.");

        var currentRole = await roles.GetByIdAsync(internalUser.RoleId, ct);

        if (currentRole is not null
            && currentRole.Name == SystemRoleNames.AccountManager
            && targetRole.Name != SystemRoleNames.AccountManager)
        {
            var assignments = await accountManagerAssignments
                .ListByAccountManagerIdAsync(internalUser.Id, ct);

            if (assignments.Count > 0)
                return Result.Failure(
                    $"This user is the Account Manager for {assignments.Count} customer(s). " +
                    "Reassign or remove those customers before changing the user's role.");
        }

        if (currentRole is not null
            && currentRole.Name == SystemRoleNames.SuperAdmin
            && targetRole.Name != SystemRoleNames.SuperAdmin)
        {
            var superAdmins = await internalUsers.GetByRoleIdAsync(currentRole.Id, ct);

            var hasAnotherActiveSuperAdmin = superAdmins.Any(x =>
                x.Id != internalUser.Id
                && x.Status == InternalUserStatus.Active);

            if (!hasAnotherActiveSuperAdmin)
                return Result.Failure(
                    "Cannot change the role of the last active Super Admin. " +
                    "Assign the Super Admin role to another active user first.");
        }

        internalUser.ChangeRole(request.RoleId);

        await identityUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
