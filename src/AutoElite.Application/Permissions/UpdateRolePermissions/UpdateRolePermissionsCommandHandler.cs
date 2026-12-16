using AutoElite.Domain.Policies;

namespace AutoElite.Application.Permissions.UpdateRolePermissions;

/// <summary>
/// Keeps a choice only where it differs from the default: a new one is added, an existing one changed, and one that
/// returns to the default removed.
/// </summary>
internal sealed class UpdateRolePermissionsCommandHandler(IRolePermissionRepository repository)
    : ICommandHandler<UpdateRolePermissionsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateRolePermissionsCommand command, CancellationToken cancellationToken)
    {
        var existing = (await repository.GetAllAsync(cancellationToken))
            .ToDictionary(choice => (choice.Role, choice.Permission));

        foreach (var change in command.Changes)
        {
            var isDefault = change.IsGranted == PermissionPolicy.IsGrantedByDefault(change.Role, change.Permission);
            existing.TryGetValue((change.Role, change.Permission), out var choice);

            if (isDefault)
            {
                if (choice is not null)
                    repository.Remove(choice);

                continue;
            }

            if (choice is not null)
            {
                choice.Set(change.IsGranted);
                continue;
            }

            var created = RolePermission.Create(change.Role, change.Permission, change.IsGranted);
            if (created.IsFailure)
                return created;

            repository.Add(created.Value);
        }

        return Result.Success();
    }
}
