using AutoElite.Application.StaffTasks;
using AutoElite.Application.Users;

namespace AutoElite.Application.Staff;

/// <summary>
/// Loads members of the staff for the actions about them. An administrator manages everyone; a member of the staff sees
/// their own card and enters their own absences; a manager sees who of their branches is away.
/// </summary>
internal sealed class StaffAccess(IUserRepository userRepository, IUserRoleRepository roleRepository, ICurrentUser currentUser)
{
    /// <summary>Gets whether the caller manages the staff.</summary>
    public bool MayManage => currentUser.IsInRole(UserRole.Administrator);

    /// <summary>Tells whether the caller may see the papers and the reasons of the absences of a staff member.</summary>
    /// <param name="userId">The staff member.</param>
    public bool MaySeeDetails(Guid userId) => MayManage || userId == currentUser.UserId;

    /// <summary>Loads a member of the staff the caller may act for: anyone for an administrator, oneself for the others.</summary>
    /// <param name="userId">The staff member; <see langword="null"/> for the caller.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<User>> LoadAsync(Guid? userId, CancellationToken cancellationToken)
    {
        var callerId = currentUser.GetRequiredUserId();
        var id = userId ?? callerId;
        if (id != callerId && !MayManage)
            return Result.Failure<User>(ApplicationErrors.Auth.Forbidden);

        return await FindAsync(id, cancellationToken) ?? Result.Failure<User>(ApplicationErrors.NotFound<User>());
    }

    /// <summary>Checks that a user is an active member of the staff.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckAsync(Guid userId, CancellationToken cancellationToken) =>
        await FindAsync(userId, cancellationToken) is { IsActive: true }
            ? Result.Success()
            : Result.Failure(ApplicationErrors.Staff.NotStaff);

    /// <summary>Tells whether a user holds a role.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<bool> HoldsAsync(Guid userId, UserRole role, CancellationToken cancellationToken) =>
        (await roleRepository.GetRolesAsync(userId, cancellationToken)).Contains(role);

    private async Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        await userRepository.GetByIdAsync(userId, cancellationToken) is { } user
        && (await roleRepository.GetRolesAsync(userId, cancellationToken)).Any(StaffTaskRoles.Staff.Contains)
            ? user
            : null;
}
