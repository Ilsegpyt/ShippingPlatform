namespace Api.Modules.Identity.Roles;

public sealed record GrantPermissionRequestBody(
    string PermissionKey);

public sealed record RenameRoleRequestBody(
    string Name,
    string? Description);
