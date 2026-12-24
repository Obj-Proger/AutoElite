namespace AutoElite.Application.StaffTasks.UpdateStaffTask;

/// <summary>Checks the linked record and the new watchers, and applies the changes.</summary>
internal sealed class UpdateStaffTaskCommandHandler(
    StaffTaskAccess taskAccess,
    TaskSubjects taskSubjects,
    TaskAssignees taskAssignees,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<UpdateStaffTaskCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateStaffTaskCommand command, CancellationToken cancellationToken)
    {
        var taskResult = await taskAccess.LoadForManagementAsync(command.TaskId, cancellationToken);
        if (taskResult.IsFailure)
            return taskResult;

        var subjectResult = await taskSubjects.ResolveAsync(command.SubjectKind, command.SubjectId, cancellationToken);
        if (subjectResult.IsFailure)
            return subjectResult;

        // Someone who followed the task before may have left since; they do not stand in the way of the change.
        var watchersResult = await taskAssignees.CheckWatchersAsync(
            (command.WatcherIds ?? []).Except(taskResult.Value.WatcherIds), cancellationToken);
        if (watchersResult.IsFailure)
            return watchersResult;

        return taskResult.Value.UpdateDetails(
            new StaffTaskContent(
                command.Title, command.Description, command.DueAtUtc, subjectResult.Value, command.Recurrence, command.Priority,
                command.NeedsReview, command.WatcherIds),
            currentUser.GetRequiredUserId(),
            timeProvider.GetUtcNow().UtcDateTime);
    }
}
