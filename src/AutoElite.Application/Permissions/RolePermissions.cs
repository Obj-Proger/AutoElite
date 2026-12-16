using AutoElite.Domain.Policies;

namespace AutoElite.Application.Permissions;

/// <summary>
/// Applies the school's choices to the defaults of <see cref="PermissionPolicy"/>. The choices are loaded once per
/// request, on the first question.
/// </summary>
internal sealed class RolePermissions(IRolePermissionRepository repository, ICurrentUser currentUser) : IPermissions
{
    private Dictionary<(UserRole Role, Permission Permission), bool>? _choices;

    /// <inheritdoc />
    public async Task<bool> IsGrantedAsync(UserRole role, Permission permission, CancellationToken cancellationToken = default)
    {
        if (role == UserRole.Administrator)
            return true;

        if (!PermissionPolicy.AppliesTo(role, permission))
            return false;

        var choices = await LoadAsync(cancellationToken);

        return choices.TryGetValue((role, permission), out var isGranted)
            ? isGranted
            : PermissionPolicy.IsGrantedByDefault(role, permission);
    }

    /// <inheritdoc />
    public async Task<bool> AllowsAsync(
        Permission permission, IReadOnlyCollection<UserRole> actingAs, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actingAs);

        foreach (var role in actingAs.Where(currentUser.IsInRole))
        {
            if (!PermissionPolicy.AppliesTo(role, permission) || await IsGrantedAsync(role, permission, cancellationToken))
                return true;
        }

        return false;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Permission>> GrantedToAsync(
        IReadOnlyCollection<UserRole> roles, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(roles);

        var granted = new List<Permission>();
        foreach (var rule in PermissionPolicy.Rules)
        {
            foreach (var role in roles)
            {
                if (await IsGrantedAsync(role, rule.Permission, cancellationToken))
                {
                    granted.Add(rule.Permission);
                    break;
                }
            }
        }

        return granted;
    }

    private async Task<Dictionary<(UserRole Role, Permission Permission), bool>> LoadAsync(CancellationToken cancellationToken)
    {
        if (_choices is not null)
            return _choices;

        var choices = await repository.GetAllAsync(cancellationToken);
        _choices = choices.ToDictionary(choice => (choice.Role, choice.Permission), choice => choice.IsGranted);

        return _choices;
    }
}
