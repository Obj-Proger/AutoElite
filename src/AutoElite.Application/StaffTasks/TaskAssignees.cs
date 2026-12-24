using AutoElite.Application.Users;

namespace AutoElite.Application.StaffTasks;

/// <summary>Checks that users can be given a task, or asked to follow it, by the caller.</summary>
internal sealed class TaskAssignees(
    IUserRepository userRepository,
    IUserRoleRepository roleRepository,
    ICurrentUser currentUser)
{
    /// <summary>
    /// Checks that the user is an active staff member the caller may give tasks to: administrators give them to everyone,
    /// managers to the staff inside their branch scope, and instructors only to themselves.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (userId != currentUser.UserId && !currentUser.IsInRole(UserRole.Administrator) && !currentUser.IsInRole(UserRole.Manager))
            return Result.Failure(ApplicationErrors.StaffTask.OnlyForYourself);

        return await CheckStaffAsync(userId, ApplicationErrors.StaffTask.AssigneeNotStaff, cancellationToken);
    }

    /// <summary>Checks that the users are active staff members inside the caller's branch scope.</summary>
    /// <param name="userIds">The identifiers of the new watchers.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckWatchersAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        foreach (var userId in userIds.Distinct())
        {
            var result = await CheckStaffAsync(userId, ApplicationErrors.StaffTask.WatcherNotStaff, cancellationToken);
            if (result.IsFailure)
                return result;
        }

        return Result.Success();
    }

    private async Task<Result> CheckStaffAsync(Guid userId, Error notStaff, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is not { IsActive: true })
            return Result.Failure(notStaff);

        var roles = await roleRepository.GetRolesAsync(user.Id, cancellationToken);
        if (!roles.Any(StaffTaskRoles.Staff.Contains))
            return Result.Failure(notStaff);

        return DataScope.For(currentUser).Includes(user.BranchId)
            ? Result.Success()
            : Result.Failure(ApplicationErrors.StaffTask.AssigneeOfAnotherBranch);
    }
}
