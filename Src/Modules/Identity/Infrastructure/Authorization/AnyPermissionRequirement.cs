using Identity.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;

namespace Identity.Infrastructure.Authorization;

/// <summary>
/// Satisfied when the user holds ANY of the listed permissions.
/// Evaluated by PermissionAuthorizationHandler with the same rules as PermissionRequirement.
/// </summary>
public sealed class AnyPermissionRequirement : IAuthorizationRequirement
{
    public IReadOnlyList<PermissionKey> Permissions { get; }

    public AnyPermissionRequirement(IEnumerable<PermissionKey> permissions)
    {
        Permissions = permissions.Distinct().ToArray();

        if (Permissions.Count == 0)
            throw new ArgumentException("At least one permission is required.", nameof(permissions));
    }
}
