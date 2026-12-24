using AutoElite.Application.Users;

namespace AutoElite.Application.StaffTasks;

/// <summary>
/// Loads a task for an action of the caller (see <see cref="StaffTaskRights"/>). A task the caller may not see is reported
/// as not found, and an action beyond their rights on a task they see as forbidden.
/// </summary>
internal sealed class StaffTaskAccess(
    IRepository<StaffTask> taskRepository,
    IUserRepository userRepository,
    ICurrentUser currentUser)
{
    /// <summary>Loads the task for reading and commenting.</summary>
    /// <param name="taskId">The identifier of the task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<Result<StaffTask>> LoadForReadingAsync(Guid taskId, CancellationToken cancellationToken) =>
        LoadAsync(taskId, rights => rights.MaySee, cancellationToken);

    /// <summary>Loads the task for editing, reassigning and the like.</summary>
    /// <param name="taskId">The identifier of the task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<Result<StaffTask>> LoadForManagementAsync(Guid taskId, CancellationToken cancellationToken) =>
        LoadAsync(taskId, rights => rights.MayEdit, cancellationToken);

    /// <summary>Loads the task for work on it: starting, completing or reopening.</summary>
    /// <param name="taskId">The identifier of the task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<Result<StaffTask>> LoadForWorkAsync(Guid taskId, CancellationToken cancellationToken) =>
        LoadAsync(taskId, rights => rights.MayWork, cancellationToken);

    /// <summary>Loads the task for checking the work.</summary>
    /// <param name="taskId">The identifier of the task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<Result<StaffTask>> LoadForReviewAsync(Guid taskId, CancellationToken cancellationToken) =>
        LoadAsync(taskId, rights => rights.MayReview, cancellationToken);

    /// <summary>Tells what the caller may do with a task.</summary>
    /// <param name="task">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<StaffTaskRights> RightsOnAsync(StaffTask task, CancellationToken cancellationToken)
    {
        var assignee = await userRepository.GetByIdAsync(task.AssigneeId, cancellationToken);

        return StaffTaskRights.Of(currentUser, task.AssigneeId, assignee?.BranchId, task.SetByUserId, task.WatcherIds);
    }

    private async Task<Result<StaffTask>> LoadAsync(
        Guid taskId, Func<StaffTaskRights, bool> isAllowed, CancellationToken cancellationToken)
    {
        var task = await taskRepository.GetByIdAsync(taskId, cancellationToken);
        var rights = task is null ? StaffTaskRights.None : await RightsOnAsync(task, cancellationToken);
        if (task is null || !rights.MaySee)
            return Result.Failure<StaffTask>(ApplicationErrors.NotFound<StaffTask>());

        return isAllowed(rights) ? task : Result.Failure<StaffTask>(ApplicationErrors.Auth.Forbidden);
    }
}
