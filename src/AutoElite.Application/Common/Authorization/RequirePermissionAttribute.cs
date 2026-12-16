namespace AutoElite.Application.Common.Authorization;

/// <summary>
/// Lets the roles of <see cref="RequireRolesAttribute"/> send the request only while they hold a permission that the
/// school can allow or forbid. A required role the permission does not apply to, and the administrator, pass as before.
/// </summary>
/// <remarks>
/// A request with this attribute must also have <see cref="RequireRolesAttribute"/>. When only some calls of a request
/// need the permission, for example a manager booking a lesson for a student but not the student booking it, the handler
/// checks it with <see cref="IPermissions"/> instead.
/// </remarks>
/// <param name="permission">The permission the caller needs.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequirePermissionAttribute(Permission permission) : Attribute
{
    /// <summary>Gets the permission the caller needs.</summary>
    public Permission Permission { get; } = permission;
}
