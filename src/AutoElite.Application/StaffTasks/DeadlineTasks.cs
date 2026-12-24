using AutoElite.Application.Common.Localization;
using AutoElite.Application.Users;

namespace AutoElite.Application.StaffTasks;

/// <summary>A deadline of a record that the system sets a task for.</summary>
/// <param name="SourceId">The record, such as a document; it has at most one open task.</param>
/// <param name="Subject">What the task is about, such as the vehicle of the document.</param>
/// <param name="Priority">How much the task matters.</param>
/// <param name="DueOn">The last day to do it, or <see langword="null"/> to leave a week.</param>
/// <param name="TitleKey">The text of the title, one of <see cref="SystemTaskTexts"/>.</param>
/// <param name="TitleArguments">The values of the title.</param>
/// <param name="NoteKey">The text of the details.</param>
/// <param name="NoteArguments">The values of the details.</param>
internal sealed record SourceDeadline(
    Guid SourceId,
    EntityReference Subject,
    TaskPriority Priority,
    DateOnly? DueOn,
    string TitleKey,
    object?[] TitleArguments,
    string NoteKey,
    object?[] NoteArguments);

/// <summary>
/// Sets the tasks of the system for deadlines of records, such as the end of a document, and closes them once the reason is
/// gone. The jobs that remind of the deadlines use it, so a task appears together with a reminder; if someone closed the task
/// without removing the reason, the next reminder sets it again.
/// </summary>
internal sealed class DeadlineTasks(
    IStaffTaskRepository taskRepository,
    IUserRepository userRepository,
    IUserRoleRepository roleRepository,
    LocalTimes localTimes)
{
    /// <summary>The hour of the last day by which a task must be done.</summary>
    private const int DueHour = 18;

    /// <summary>The days left for a task whose deadline has no day of its own, or has passed.</summary>
    private const int DefaultDays = 7;

    /// <summary>Loads the open tasks of the system about records of a kind.</summary>
    /// <param name="subjectKind">The kind of the records.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Dictionary<Guid, StaffTask>> GetOpenAsync(EntityKind subjectKind, CancellationToken cancellationToken) =>
        (await taskRepository.GetOpenOfSystemAsync(subjectKind, cancellationToken)).ToDictionary(task => task.SourceId!.Value);

    /// <summary>Closes the tasks whose reason is gone, such as those of a document that was renewed.</summary>
    /// <param name="open">The open tasks by the record of their deadline.</param>
    /// <param name="dueSourceIds">The records whose deadlines are still near or past.</param>
    /// <param name="utcNow">The current UTC time.</param>
    public static void CloseSettled(Dictionary<Guid, StaffTask> open, IReadOnlySet<Guid> dueSourceIds, DateTime utcNow)
    {
        foreach (var (sourceId, task) in open)
        {
            if (!dueSourceIds.Contains(sourceId))
                task.Complete(null, utcNow);
        }
    }

    /// <summary>Sets a task for a deadline that has none open. Nobody to give it to means no task.</summary>
    /// <param name="deadline">The deadline.</param>
    /// <param name="assigneeId">Who should do it, or <see langword="null"/> for an administrator of the branch.</param>
    /// <param name="branchId">The branch of the record, whose time the deadline is in.</param>
    /// <param name="open">The open tasks by the record of their deadline; the new task is added.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task SetAsync(
        SourceDeadline deadline,
        Guid? assigneeId,
        Guid? branchId,
        Dictionary<Guid, StaffTask> open,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (open.ContainsKey(deadline.SourceId) || await AssigneeAsync(assigneeId, branchId, cancellationToken) is not { } assignee)
            return;

        var timeZone = await localTimes.GetTimeZoneAsync(branchId, cancellationToken);
        var weekLater = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, timeZone)).AddDays(DefaultDays);
        var dueAtUtc = UtcOf(deadline.DueOn ?? weekLater, timeZone);
        if (dueAtUtc <= utcNow)
            dueAtUtc = UtcOf(weekLater, timeZone);

        var culture = assignee.PreferredLanguage.ToCulture();
        var title = SystemTaskTexts.Get(deadline.TitleKey, culture, deadline.TitleArguments);
        var taskResult = StaffTask.CreateForSource(
            new StaffTaskContent(
                title.Length > StaffTask.MaxTitleLength ? title[..StaffTask.MaxTitleLength] : title,
                SystemTaskTexts.Get(deadline.NoteKey, culture, deadline.NoteArguments),
                dueAtUtc,
                deadline.Subject,
                Priority: deadline.Priority),
            assignee.Id,
            deadline.SourceId,
            utcNow);
        if (taskResult.IsFailure)
            return;

        taskRepository.Add(taskResult.Value);
        open.Add(deadline.SourceId, taskResult.Value);
    }

    private async Task<User?> AssigneeAsync(Guid? assigneeId, Guid? branchId, CancellationToken cancellationToken)
    {
        if (assigneeId is { } id && await userRepository.GetByIdAsync(id, cancellationToken) is { IsActive: true } assignee)
            return assignee;

        // An administrator of the branch itself knows its vehicles better than one of the whole school.
        return (await roleRepository.GetActiveHoldersAsync(UserRole.Administrator, branchId, cancellationToken))
            .OrderByDescending(user => user.BranchId == branchId)
            .ThenBy(user => user.Id)
            .FirstOrDefault();
    }

    private static DateTime UtcOf(DateOnly day, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(DueHour, 0), DateTimeKind.Unspecified), timeZone);
}
