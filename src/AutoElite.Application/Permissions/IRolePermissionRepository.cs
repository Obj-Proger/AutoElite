namespace AutoElite.Application.Permissions;

/// <summary>Loads, adds and removes the school's choices of permissions for roles.</summary>
public interface IRolePermissionRepository : IRepository<RolePermission>
{
    /// <summary>Loads every choice the school made; there are at most as many as permissions times roles.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<RolePermission>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes a choice, so that the role holds the default again; it is deleted on the next save.</summary>
    /// <param name="rolePermission">The choice to remove.</param>
    void Remove(RolePermission rolePermission);
}
