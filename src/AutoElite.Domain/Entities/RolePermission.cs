using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A choice of the school that differs from the default of <see cref="PermissionPolicy"/>: whether a role holds a
/// permission. Only such choices are kept; a role holds the default for every permission without one.
/// </summary>
/// <remarks>
/// The pair of role and permission is unique, which the persistence layer keeps so. When and by whom the choice was
/// made is recorded by the audit properties.
/// </remarks>
public sealed class RolePermission : AuditableEntity
{
    /// <summary>Gets the role the choice is made for.</summary>
    public UserRole Role { get; private set; }

    /// <summary>Gets the permission the choice is made for.</summary>
    public Permission Permission { get; private set; }

    /// <summary>Gets a value indicating whether the role holds the permission.</summary>
    public bool IsGranted { get; private set; }

    private RolePermission(Guid id, UserRole role, Permission permission, bool isGranted) : base(id)
    {
        Role = role;
        Permission = permission;
        IsGranted = isGranted;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private RolePermission()
    {
    }

    /// <summary>Records whether a role holds a permission.</summary>
    /// <param name="role">The role.</param>
    /// <param name="permission">The permission.</param>
    /// <param name="isGranted">Whether the role holds the permission.</param>
    /// <returns>The choice, or a failure if the school cannot change the permission for the role.</returns>
    public static Result<RolePermission> Create(UserRole role, Permission permission, bool isGranted)
    {
        var configurable = PermissionPolicy.CanConfigure(role, permission);
        if (configurable.IsFailure)
            return Result.Failure<RolePermission>(configurable.Error);

        return new RolePermission(Guid.CreateVersion7(), role, permission, isGranted);
    }

    /// <summary>Changes whether the role holds the permission.</summary>
    /// <param name="isGranted">Whether the role holds the permission.</param>
    public void Set(bool isGranted) => IsGranted = isGranted;
}
