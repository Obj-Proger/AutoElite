using AutoElite.Application.Permissions;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads, adds and removes the school's choices of permissions for roles.</summary>
internal sealed class RolePermissionRepository(AutoEliteDbContext dbContext)
    : Repository<RolePermission>(dbContext), IRolePermissionRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<RolePermission>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Aggregates.ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(RolePermission rolePermission) => Aggregates.Remove(rolePermission);
}
