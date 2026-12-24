namespace AutoElite.Application.StaffTasks;

/// <summary>What the caller may do with a task.</summary>
/// <param name="MaySee">Whether the caller may read the task, its files and comments, and write comments.</param>
/// <param name="MayWork">Whether the caller may start, complete and reopen the task.</param>
/// <param name="MayEdit">Whether the caller may change what the task says and give it to someone else.</param>
/// <param name="MayReview">
/// Whether the caller may close a task that needs a review and return it to work; an assignee may not check their own work
/// unless they set the task themselves.
/// </param>
public sealed record StaffTaskRights(bool MaySee, bool MayWork, bool MayEdit, bool MayReview)
{
    /// <summary>Gets the rights of a caller who has nothing to do with the task.</summary>
    public static StaffTaskRights None { get; } = new(false, false, false, false);

    /// <summary>
    /// Decides the rights. A task belongs to the branch of its assignee: a manager manages the tasks of the staff inside
    /// their branch scope, an administrator every task, and whoever set a task manages it too. The assignee works on it, and
    /// watchers only see it.
    /// </summary>
    /// <param name="caller">The caller.</param>
    /// <param name="assigneeId">The staff member responsible.</param>
    /// <param name="assigneeBranchId">The branch of the assignee, if they are tied to one.</param>
    /// <param name="setByUserId">Who set the task, if a person did.</param>
    /// <param name="watcherIds">Who follows the task.</param>
    internal static StaffTaskRights Of(
        ICurrentUser caller, Guid assigneeId, Guid? assigneeBranchId, Guid? setByUserId, IEnumerable<Guid> watcherIds)
    {
        if (caller.UserId is not { } callerId)
            return None;

        var isAuthor = setByUserId == callerId;
        var isAssignee = assigneeId == callerId;
        var manages = isAuthor
            || caller.IsInRole(UserRole.Administrator)
            || (caller.IsInRole(UserRole.Manager) && DataScope.For(caller).Includes(assigneeBranchId));

        return new StaffTaskRights(
            manages || isAssignee || watcherIds.Contains(callerId),
            manages || isAssignee,
            manages,
            manages && (isAuthor || !isAssignee));
    }
}
