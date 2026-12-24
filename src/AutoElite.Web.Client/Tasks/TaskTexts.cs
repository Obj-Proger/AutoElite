using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Common;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Tasks;

/// <summary>The words of the tasks of the staff: their state, how much they matter, when they repeat and when they are due.</summary>
public static class TaskTexts
{
    /// <summary>Gives the name of the state of a task.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The state.</param>
    /// <returns>The name.</returns>
    public static string TaskStatusName(this IStringLocalizer<WebTexts> L, StaffTaskStatus? status)
    {
        ArgumentNullException.ThrowIfNull(L);

        return status switch
        {
            StaffTaskStatus.InProgress => L["Tasks.InProgress"],
            StaffTaskStatus.OnReview => L["Tasks.OnReview"],
            StaffTaskStatus.Done => L["Tasks.Done"],
            _ => L["Tasks.New"]
        };
    }

    /// <summary>Gives the class of the badge of the state of a task.</summary>
    /// <param name="status">The state.</param>
    /// <returns>The class.</returns>
    public static string ToneOf(StaffTaskStatus? status) => status switch
    {
        StaffTaskStatus.InProgress => "accent",
        StaffTaskStatus.OnReview => "warning",
        StaffTaskStatus.Done => "success",
        _ => "muted"
    };

    /// <summary>Gives how much a task matters in words.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="priority">How much it matters.</param>
    /// <returns>The words.</returns>
    public static string PriorityName(this IStringLocalizer<WebTexts> L, TaskPriority? priority)
    {
        ArgumentNullException.ThrowIfNull(L);

        return priority switch
        {
            TaskPriority.High => L["Tasks.High"],
            TaskPriority.Urgent => L["Tasks.Urgent"],
            _ => L["Tasks.Normal"]
        };
    }

    /// <summary>Gives the class of the mark of how much a task matters.</summary>
    /// <param name="priority">How much it matters.</param>
    /// <returns>The class.</returns>
    public static string ToneOf(TaskPriority? priority) => priority switch
    {
        TaskPriority.High => "warning",
        TaskPriority.Urgent => "danger",
        _ => string.Empty
    };

    /// <summary>Gives when a task repeats in words.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="recurrence">When it repeats.</param>
    /// <returns>The words.</returns>
    public static string RecurrenceName(this IStringLocalizer<WebTexts> L, TaskRecurrence? recurrence)
    {
        ArgumentNullException.ThrowIfNull(L);

        return recurrence switch
        {
            TaskRecurrence.Daily => L["Tasks.Daily"],
            TaskRecurrence.Weekly => L["Tasks.Weekly"],
            TaskRecurrence.Monthly => L["Tasks.Monthly"],
            _ => L["Tasks.Once"]
        };
    }

    /// <summary>Tells when a task falls due against the current moment.</summary>
    /// <param name="dueAtUtc">The term.</param>
    /// <param name="now">The current moment of the user.</param>
    /// <returns>The part of the list the task belongs to.</returns>
    public static TaskTerm TermOf(DateTimeOffset? dueAtUtc, DateTimeOffset now)
    {
        if (dueAtUtc is not { } due || due < now)
            return TaskTerm.Overdue;

        var today = DateOnly.FromDateTime(now.DateTime);
        var day = DateOnly.FromDateTime(due.ToLocalTime().DateTime);
        var sunday = today.AddDays((7 - (int)today.DayOfWeek) % 7);

        return day == today ? TaskTerm.Today : day <= sunday ? TaskTerm.ThisWeek : TaskTerm.Later;
    }

    /// <summary>Gives the term of a task in words: only the time today, the day at any other time.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="dueAtUtc">The term.</param>
    /// <param name="now">The current moment of the user.</param>
    /// <param name="isLong">Whether the words name both the day and the time.</param>
    /// <returns>The words.</returns>
    public static string DueText(this IStringLocalizer<WebTexts> L, DateTimeOffset? dueAtUtc, DateTimeOffset now, bool isLong = false)
    {
        ArgumentNullException.ThrowIfNull(L);

        if (dueAtUtc is not { } due)
            return string.Empty;

        var local = due.ToLocalTime().DateTime;
        var today = DateOnly.FromDateTime(now.DateTime);
        var time = local.ToString("t", CultureInfo.CurrentCulture);
        if (DateOnly.FromDateTime(local) == today)
            return Format(isLong ? L["Tasks.TodayUntil"] : L["Tasks.Until"], time);

        var day = Days.Of(DateOnly.FromDateTime(local), today);

        return isLong ? Format(L["Tasks.DayUntil"], day, time) : day;
    }

    /// <summary>Gives the class of the term of a task: red once it passed, yellow today.</summary>
    /// <param name="status">The state of the task.</param>
    /// <param name="dueAtUtc">The term.</param>
    /// <param name="now">The current moment of the user.</param>
    /// <returns>The class.</returns>
    public static string DueTone(StaffTaskStatus? status, DateTimeOffset? dueAtUtc, DateTimeOffset now) =>
        status == StaffTaskStatus.Done ? string.Empty : TermOf(dueAtUtc, now) switch
        {
            TaskTerm.Overdue => "danger",
            TaskTerm.Today => "warning",
            _ => string.Empty
        };

    /// <summary>Gives the line under the title of a task: what it is about, who set it and what it waits for.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="task">The task.</param>
    /// <returns>The line.</returns>
    public static string LineOf(this IStringLocalizer<WebTexts> L, StaffTaskListItem task)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(task);

        return string.Join(" · ", new string?[]
        {
            task.SubjectName,
            task.IsSetBySystem == true ? L["Tasks.SetBySystem"].Value : null,
            task.Status is StaffTaskStatus.InProgress or StaffTaskStatus.OnReview ? L.TaskStatusName(task.Status) : null,
            task.Recurrence is null or TaskRecurrence.None ? null : L.RecurrenceName(task.Recurrence)
        }.Where(part => !string.IsNullOrEmpty(part)));
    }

    private static string Format(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);
}
