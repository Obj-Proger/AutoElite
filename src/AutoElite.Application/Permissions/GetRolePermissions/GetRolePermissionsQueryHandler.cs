using AutoElite.Domain.Policies;

namespace AutoElite.Application.Permissions.GetRolePermissions;

/// <summary>Builds the matrix from the catalog, with the school's choices applied.</summary>
internal sealed class GetRolePermissionsQueryHandler(IPermissions permissions)
    : IQueryHandler<GetRolePermissionsQuery, RolePermissionMatrix>
{
    /// <inheritdoc />
    public async Task<Result<RolePermissionMatrix>> Handle(GetRolePermissionsQuery query, CancellationToken cancellationToken)
    {
        var settings = new List<PermissionSetting>(PermissionPolicy.Rules.Count);
        foreach (var rule in PermissionPolicy.Rules)
        {
            var values = new List<RolePermissionValue>(rule.Roles.Count);
            foreach (var entry in rule.Roles)
            {
                var isGranted = await permissions.IsGrantedAsync(entry.Role, rule.Permission, cancellationToken);
                values.Add(new RolePermissionValue(entry.Role, isGranted, entry.GrantedByDefault));
            }

            settings.Add(new PermissionSetting(rule.Permission, rule.Area, values));
        }

        return new RolePermissionMatrix(settings);
    }
}
