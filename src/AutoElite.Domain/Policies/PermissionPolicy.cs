using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>
/// The catalog of <see cref="Permission"/> values: the area each belongs to, the roles it applies to, and whether those
/// roles hold it until the school changes that. The defaults keep the behaviour the roles had before permissions could
/// be configured.
/// </summary>
/// <remarks>
/// An administrator holds every permission and is not listed. A permission does not apply to a role whose work does not
/// include the action; such a role is neither limited nor widened by it, which keeps, for example, a manager's access
/// to contacts outside of <see cref="Permission.ViewStudentContacts"/>.
/// </remarks>
public static class PermissionPolicy
{
    /// <summary>Gets every permission with its area and the roles it applies to, in the order the settings show them.</summary>
    public static IReadOnlyList<PermissionRule> Rules { get; } =
    [
        new(Permission.ViewStudentContacts, PermissionArea.Students,
            [new(UserRole.DrivingInstructor, true), new(UserRole.TheoryInstructor, true)]),
        new(Permission.ChangeContractPrice, PermissionArea.Contracts, [new(UserRole.Manager, true)]),
        new(Permission.TerminateContract, PermissionArea.Contracts, [new(UserRole.Manager, true)]),
        new(Permission.RefundPayments, PermissionArea.Payments, [new(UserRole.Manager, true)]),
        new(Permission.CancelPayments, PermissionArea.Payments, [new(UserRole.Manager, true)]),
        new(Permission.ManageDrivingBookings, PermissionArea.Schedule, [new(UserRole.Manager, true)]),
        new(Permission.ManageStudyGroups, PermissionArea.Schedule, [new(UserRole.Manager, true)]),
        new(Permission.ManageUsers, PermissionArea.Users, [new(UserRole.Manager, true)]),
        new(Permission.ViewAnalytics, PermissionArea.Reports, [new(UserRole.Manager, true)]),
        new(Permission.ViewRevenue, PermissionArea.Reports, [new(UserRole.Manager, true)]),
        new(Permission.ExportReports, PermissionArea.Reports, [new(UserRole.Manager, true)])
    ];

    private static readonly Dictionary<Permission, PermissionRule> _byPermission =
        Rules.ToDictionary(rule => rule.Permission);

    /// <summary>Gets the rule of a permission.</summary>
    /// <param name="permission">The permission.</param>
    /// <exception cref="ArgumentOutOfRangeException">The permission is not in the catalog.</exception>
    public static PermissionRule RuleOf(Permission permission) =>
        _byPermission.TryGetValue(permission, out var rule)
            ? rule
            : throw new ArgumentOutOfRangeException(nameof(permission), permission, "The permission is not in the catalog.");

    /// <summary>Checks whether the school can allow or forbid a permission for a role.</summary>
    /// <param name="role">The role.</param>
    /// <param name="permission">The permission.</param>
    /// <returns>
    /// <see langword="true"/> if the permission is in the catalog and applies to the role; never for an administrator,
    /// who always holds it.
    /// </returns>
    public static bool AppliesTo(UserRole role, Permission permission) =>
        _byPermission.TryGetValue(permission, out var rule) && rule.Roles.Any(entry => entry.Role == role);

    /// <summary>Checks whether a role holds a permission while the school has not changed it.</summary>
    /// <param name="role">The role.</param>
    /// <param name="permission">The permission.</param>
    /// <returns>
    /// <see langword="true"/> for an administrator, and for a role the permission applies to and is granted by default.
    /// </returns>
    public static bool IsGrantedByDefault(UserRole role, Permission permission) =>
        role == UserRole.Administrator
        || (_byPermission.TryGetValue(permission, out var rule)
            && rule.Roles.Any(entry => entry.Role == role && entry.GrantedByDefault));

    /// <summary>Checks whether the school can change a permission for a role.</summary>
    /// <param name="role">The role.</param>
    /// <param name="permission">The permission.</param>
    /// <returns>Success, or a failure if either value is not defined or the permission does not apply to the role.</returns>
    public static Result CanConfigure(UserRole role, Permission permission)
    {
        var roleResult = Guard.DefinedEnum(role, DomainErrors.RolePermission.RoleNotDefined);
        if (roleResult.IsFailure)
            return Result.Failure(roleResult.Error);

        var permissionResult = Guard.DefinedEnum(permission, DomainErrors.RolePermission.PermissionNotDefined);
        if (permissionResult.IsFailure)
            return Result.Failure(permissionResult.Error);

        return AppliesTo(role, permission)
            ? Result.Success()
            : Result.Failure(DomainErrors.RolePermission.NotApplicable);
    }
}

/// <summary>A permission in the <see cref="PermissionPolicy"/> catalog.</summary>
/// <param name="Permission">The permission.</param>
/// <param name="Area">The area of work it belongs to.</param>
/// <param name="Roles">The roles it applies to, with their defaults.</param>
public sealed record PermissionRule(Permission Permission, PermissionArea Area, IReadOnlyList<PermissionDefault> Roles);

/// <summary>A role that a permission applies to, and whether the role holds it by default.</summary>
/// <param name="Role">The role.</param>
/// <param name="GrantedByDefault">Whether the role holds the permission until the school changes it.</param>
public sealed record PermissionDefault(UserRole Role, bool GrantedByDefault);
