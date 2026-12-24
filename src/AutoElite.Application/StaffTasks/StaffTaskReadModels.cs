namespace AutoElite.Application.StaffTasks;

/// <summary>Which of the tasks the caller may see a list shows.</summary>
public enum StaffTaskView
{
    /// <summary>Every task the caller may see.</summary>
    All = 1,

    /// <summary>The tasks the caller does.</summary>
    Mine = 2,

    /// <summary>The tasks the caller set.</summary>
    SetByMe = 3,

    /// <summary>The tasks the caller follows.</summary>
    Watched = 4
}

/// <summary>Who reads tasks: they see the tasks they do, set or follow, and those of the staff they manage.</summary>
/// <param name="UserId">The reader.</param>
/// <param name="ManagedScope">
/// The branches whose staff's tasks the reader manages, staff without a branch being in every scope; <see langword="null"/>
/// for a reader who manages nobody.
/// </param>
public sealed record StaffTaskReader(Guid UserId, DataScope? ManagedScope)
{
    /// <summary>Gets the reader the caller is.</summary>
    /// <param name="currentUser">The caller.</param>
    internal static StaffTaskReader Of(ICurrentUser currentUser) =>
        new(
            currentUser.GetRequiredUserId(),
            currentUser.IsInRole(UserRole.Administrator) || currentUser.IsInRole(UserRole.Manager)
                ? DataScope.For(currentUser)
                : null);
}

/// <summary>The conditions of the task list; a condition that is <see langword="null"/> does not filter.</summary>
/// <param name="AssigneeId">Only tasks of this staff member.</param>
/// <param name="Status">Only tasks in this status.</param>
/// <param name="OverdueBeforeUtc">Only open tasks whose deadline is earlier than this UTC time, the current time.</param>
/// <param name="Subject">Only tasks about this record.</param>
/// <param name="View">Which of the tasks the reader may see to show.</param>
/// <param name="OpenOnly">Only tasks that are not done.</param>
public sealed record StaffTaskListFilter(
    Guid? AssigneeId,
    StaffTaskStatus? Status,
    DateTime? OverdueBeforeUtc,
    EntityReference? Subject,
    StaffTaskView View = StaffTaskView.All,
    bool OpenOnly = false);

/// <summary>A row of the task list.</summary>
/// <param name="Id">The identifier of the task.</param>
/// <param name="Title">The title.</param>
/// <param name="AssigneeId">The staff member responsible.</param>
/// <param name="AssigneeName">The full name of the assignee.</param>
/// <param name="DueAtUtc">The deadline.</param>
/// <param name="Status">The status.</param>
/// <param name="Priority">How much the task matters.</param>
/// <param name="Recurrence">How often the task repeats.</param>
/// <param name="NeedsReview">Whether the work is checked before the task is closed.</param>
/// <param name="IsSetBySystem">Whether the system set the task.</param>
/// <param name="Subject">The record the task is about, if any.</param>
/// <param name="SubjectName">The name of that record, for a person, a contract, a vehicle, a group or a lead.</param>
/// <param name="CommentCount">The number of comments.</param>
/// <param name="FileCount">The number of attached files.</param>
public sealed record StaffTaskListItem(
    Guid Id,
    string Title,
    Guid AssigneeId,
    string AssigneeName,
    DateTime DueAtUtc,
    StaffTaskStatus Status,
    TaskPriority Priority,
    TaskRecurrence Recurrence,
    bool NeedsReview,
    bool IsSetBySystem,
    EntityReference? Subject,
    string? SubjectName,
    int CommentCount,
    int FileCount);

/// <summary>How many open tasks each view of the list has.</summary>
/// <param name="All">Every open task the caller may see.</param>
/// <param name="Mine">The open tasks the caller does.</param>
/// <param name="SetByMe">The open tasks the caller set.</param>
/// <param name="Watched">The open tasks the caller follows.</param>
/// <param name="MineOverdue">The tasks the caller does that are past their deadline.</param>
public sealed record StaffTaskCounts(int All, int Mine, int SetByMe, int Watched, int MineOverdue);

/// <summary>A person of a task.</summary>
/// <param name="Id">The identifier of the user.</param>
/// <param name="Name">The full name.</param>
public sealed record StaffTaskPerson(Guid Id, string Name);

/// <summary>A comment on a task.</summary>
/// <param name="Id">The identifier of the comment.</param>
/// <param name="AuthorId">Who wrote it.</param>
/// <param name="AuthorName">The full name of the author.</param>
/// <param name="Text">The text.</param>
/// <param name="WrittenAtUtc">When it was written.</param>
public sealed record StaffTaskCommentItem(Guid Id, Guid AuthorId, string AuthorName, string Text, DateTime WrittenAtUtc);

/// <summary>The card of a task; its files are read as the documents of the task.</summary>
/// <param name="Id">The identifier of the task.</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The description, if any.</param>
/// <param name="AssigneeId">The staff member responsible.</param>
/// <param name="AssigneeName">The full name of the assignee.</param>
/// <param name="AssigneeBranchId">The branch of the assignee, which decides which managers manage the task.</param>
/// <param name="DueAtUtc">The deadline.</param>
/// <param name="Status">The status.</param>
/// <param name="Priority">How much the task matters.</param>
/// <param name="Recurrence">How often the task repeats.</param>
/// <param name="NeedsReview">Whether the work is checked before the task is closed.</param>
/// <param name="Subject">The record the task is about, if any.</param>
/// <param name="SubjectName">The name of that record, for a person, a contract, a vehicle, a group or a lead.</param>
/// <param name="CompletedAtUtc">When the task was completed, if it is done.</param>
/// <param name="CreatedAtUtc">When the task was set.</param>
/// <param name="CreatedByUserId">The user who set the task, or <see langword="null"/> for the system.</param>
/// <param name="CreatedByName">The full name of that user.</param>
/// <param name="Watchers">Who follows the task.</param>
/// <param name="Comments">The comments, the oldest first.</param>
/// <param name="Rights">What the caller may do with the task.</param>
public sealed record StaffTaskDetails(
    Guid Id,
    string Title,
    string? Description,
    Guid AssigneeId,
    string AssigneeName,
    Guid? AssigneeBranchId,
    DateTime DueAtUtc,
    StaffTaskStatus Status,
    TaskPriority Priority,
    TaskRecurrence Recurrence,
    bool NeedsReview,
    EntityReference? Subject,
    string? SubjectName,
    DateTime? CompletedAtUtc,
    DateTime CreatedAtUtc,
    Guid? CreatedByUserId,
    string? CreatedByName,
    IReadOnlyList<StaffTaskPerson> Watchers,
    IReadOnlyList<StaffTaskCommentItem> Comments,
    StaffTaskRights Rights);
