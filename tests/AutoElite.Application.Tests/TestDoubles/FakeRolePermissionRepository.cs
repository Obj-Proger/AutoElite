using AutoElite.Application.Common.Abstractions;
using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Permissions;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeRolePermissionRepository : InMemoryRepository<RolePermission>, IRolePermissionRepository
{
    public Task<IReadOnlyList<RolePermission>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RolePermission>>([.. Items]);

    /// <summary>Records that the school forbids or allows a permission for a role.</summary>
    public FakeRolePermissionRepository With(UserRole role, Permission permission, bool isGranted)
    {
        Seed(RolePermission.Create(role, permission, isGranted).Value);

        return this;
    }

    /// <summary>Builds the permissions of a caller with the choices of this repository.</summary>
    public IPermissions For(ICurrentUser caller) => new RolePermissions(this, caller);
}
