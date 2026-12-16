namespace AutoElite.Application.Common.Authorization;

/// <summary>
/// Answers whether roles hold the permissions that the school can allow or forbid, with the school's choices applied to
/// the defaults of <see cref="Domain.Policies.PermissionPolicy"/>.
/// </summary>
public interface IPermissions
{
    /// <summary>Checks whether a role holds a permission.</summary>
    /// <param name="role">The role.</param>
    /// <param name="permission">The permission.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>
    /// <see langword="true"/> for an administrator, and for a role the permission applies to that holds it; otherwise
    /// <see langword="false"/>, also for a role the permission does not apply to.
    /// </returns>
    Task<bool> IsGrantedAsync(UserRole role, Permission permission, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether the current user may act in one of the given roles where the permission matters: they hold one of
    /// the roles, and that role is the administrator, the permission does not apply to it, or it holds the permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <param name="actingAs">The roles in which the user would act.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> AllowsAsync(Permission permission, IReadOnlyCollection<UserRole> actingAs, CancellationToken cancellationToken = default);

    /// <summary>Gets the permissions that any of the roles holds, in the order of the catalog.</summary>
    /// <param name="roles">The roles, for example those of a user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Permission>> GrantedToAsync(IReadOnlyCollection<UserRole> roles, CancellationToken cancellationToken = default);
}
