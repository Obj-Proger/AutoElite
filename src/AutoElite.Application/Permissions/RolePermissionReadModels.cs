namespace AutoElite.Application.Permissions;

/// <summary>Every permission the school can allow or forbid, with what each role holds now.</summary>
/// <param name="Permissions">The permissions in the order of the catalog, grouped by area.</param>
public sealed record RolePermissionMatrix(IReadOnlyList<PermissionSetting> Permissions);

/// <summary>A permission and what the roles it applies to hold.</summary>
/// <param name="Permission">The permission.</param>
/// <param name="Area">The area of work it belongs to.</param>
/// <param name="Roles">The roles it applies to; the administrator, who holds every permission, is not listed.</param>
public sealed record PermissionSetting(Permission Permission, PermissionArea Area, IReadOnlyList<RolePermissionValue> Roles);

/// <summary>Whether a role holds a permission, and whether that is the default.</summary>
/// <param name="Role">The role.</param>
/// <param name="IsGranted">Whether the role holds the permission now.</param>
/// <param name="GrantedByDefault">Whether the role holds it until the school changes that.</param>
public sealed record RolePermissionValue(UserRole Role, bool IsGranted, bool GrantedByDefault);

/// <summary>A choice of whether a role holds a permission.</summary>
/// <param name="Role">The role.</param>
/// <param name="Permission">The permission.</param>
/// <param name="IsGranted">Whether the role holds the permission.</param>
public sealed record RolePermissionChange(UserRole Role, Permission Permission, bool IsGranted);
