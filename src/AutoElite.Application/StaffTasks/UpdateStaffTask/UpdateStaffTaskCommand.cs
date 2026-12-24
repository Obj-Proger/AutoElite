namespace AutoElite.Application.StaffTasks.UpdateStaffTask;

/// <summary>
/// Changes what an open task says: whoever set it, or a manager or administrator who manages it. A new deadline allows a new overdue
/// reminder.
/// </summary>
/// <param name="TaskId">The identifier of the task.</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The description, if any.</param>
/// <param name="DueAtUtc">The deadline in UTC; a changed deadline must be in the future.</param>
/// <param name="SubjectKind">The kind of the record the task is about, if any.</param>
/// <param name="SubjectId">The identifier of that record; given together with the kind.</param>
/// <param name="Recurrence">How often the task repeats.</param>
/// <param name="Priority">How much the task matters.</param>
/// <param name="NeedsReview">Whether whoever set the task checks the work before it is closed.</param>
/// <param name="WatcherIds">The staff members who follow the task; <see langword="null"/> for none.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor)]
public sealed record UpdateStaffTaskCommand(
    Guid TaskId,
    string? Title,
    string? Description,
    DateTime DueAtUtc,
    EntityKind? SubjectKind,
    Guid? SubjectId,
    TaskRecurrence Recurrence = TaskRecurrence.None,
    TaskPriority Priority = TaskPriority.Normal,
    bool NeedsReview = false,
    IReadOnlyList<Guid>? WatcherIds = null) : ICommand;
