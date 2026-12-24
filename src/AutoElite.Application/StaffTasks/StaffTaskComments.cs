namespace AutoElite.Application.StaffTasks;

/// <summary>Writes a comment on a task; everyone who sees the task may, and the other people of the task are told.</summary>
/// <param name="TaskId">The identifier of the task.</param>
/// <param name="Text">The text.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor)]
public sealed record AddStaffTaskCommentCommand(Guid TaskId, string? Text) : ICommand<Guid>;

/// <summary>Handles <see cref="AddStaffTaskCommentCommand"/>.</summary>
internal sealed class AddStaffTaskCommentCommandHandler(StaffTaskAccess taskAccess, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<AddStaffTaskCommentCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddStaffTaskCommentCommand command, CancellationToken cancellationToken)
    {
        var taskResult = await taskAccess.LoadForReadingAsync(command.TaskId, cancellationToken);
        if (taskResult.IsFailure)
            return Result.Failure<Guid>(taskResult.Error);

        var commentResult = taskResult.Value.AddComment(
            currentUser.GetRequiredUserId(), command.Text, timeProvider.GetUtcNow().UtcDateTime);

        return commentResult.IsSuccess ? commentResult.Value.Id : Result.Failure<Guid>(commentResult.Error);
    }
}
