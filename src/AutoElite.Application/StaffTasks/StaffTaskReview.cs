namespace AutoElite.Application.StaffTasks;

/// <summary>
/// Returns a task on review to its assignee: whoever set it, or a manager or administrator who manages it. The work is
/// accepted by completing the task.
/// </summary>
/// <param name="TaskId">The identifier of the task.</param>
/// <param name="Reason">What to redo, if said; it stays as a comment.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor)]
public sealed record ReturnStaffTaskCommand(Guid TaskId, string? Reason) : ICommand;

/// <summary>Handles <see cref="ReturnStaffTaskCommand"/>.</summary>
internal sealed class ReturnStaffTaskCommandHandler(StaffTaskAccess taskAccess, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<ReturnStaffTaskCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ReturnStaffTaskCommand command, CancellationToken cancellationToken)
    {
        var taskResult = await taskAccess.LoadForReviewAsync(command.TaskId, cancellationToken);

        return taskResult.IsSuccess
            ? taskResult.Value.ReturnToWork(currentUser.GetRequiredUserId(), command.Reason, timeProvider.GetUtcNow().UtcDateTime)
            : taskResult;
    }
}
