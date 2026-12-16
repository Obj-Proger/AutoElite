namespace AutoElite.Application.Permissions.GetRolePermissions;

/// <summary>Reads every permission the school can allow or forbid, with what each role holds now.</summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetRolePermissionsQuery : IQuery<RolePermissionMatrix>;
