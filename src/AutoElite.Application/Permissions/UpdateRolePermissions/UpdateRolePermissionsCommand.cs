namespace AutoElite.Application.Permissions.UpdateRolePermissions;

/// <summary>
/// Changes whether roles hold permissions. Only the listed pairs change; a choice equal to the default is kept as the
/// default, so that a later change of the default applies to it.
/// </summary>
/// <param name="Changes">The choices; each pair of role and permission at most once.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateRolePermissionsCommand(IReadOnlyList<RolePermissionChange> Changes) : ICommand;
