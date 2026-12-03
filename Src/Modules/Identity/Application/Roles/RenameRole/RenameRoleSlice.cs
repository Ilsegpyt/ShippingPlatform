using BuildingBlocks.Application;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Domain.Repositories;
using MediatR;

namespace Identity.Application.Roles.RenameRole;

public sealed record RenameRoleCommand(Guid RoleId, string Name, string Description) : IRequest<Result>;

public sealed class RenameRoleValidator : AbstractValidator<RenameRoleCommand>
{
    public RenameRoleValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

/// <summary>
/// Updates a role's Name and Description. System/seeded roles keep their Name
/// (only Description may change), and no role may be renamed to a system name.
/// </summary>
public sealed class RenameRoleHandler(
    IRoleRepository roles,
    IIdentityUnitOfWork identityUnitOfWork)
    : IRequestHandler<RenameRoleCommand, Result>
{
    public async Task<Result> Handle(RenameRoleCommand request, CancellationToken ct)
    {
        var role = await roles.GetByIdAsync(request.RoleId, ct);

        if (role is null)
            return Result.Failure("Role not found.");

        var newName = request.Name.Trim();
        var nameChanged = !string.Equals(role.Name, newName, StringComparison.Ordinal);

        if (nameChanged)
        {
            if (SystemRoleNames.IsReserved(role.Name))
                return Result.Failure(
                    $"'{role.Name}' is a system role and cannot be renamed. Only its description can be changed.");

            if (SystemRoleNames.IsReserved(newName))
                return Result.Failure(
                    $"'{newName}' is a reserved system role name.");

            var existing = await roles.GetByNameAsync(newName, ct);

            if (existing is not null && existing.Id != role.Id)
                return Result.Failure($"A role named '{newName}' already exists.");
        }

        role.Rename(newName, request.Description ?? string.Empty);

        roles.Update(role);

        await identityUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
