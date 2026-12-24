using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>When a task is due, the way the list groups the tasks.</summary>
internal enum TaskTerm
{
    /// <summary>The term has passed.</summary>
    Overdue,

    /// <summary>By the end of the current day.</summary>
    Today,

    /// <summary>By Sunday.</summary>
    ThisWeek,

    /// <summary>After Sunday.</summary>
    Later
}

/// <summary>How a task of the staff reads in the application.</summary>
internal static class TaskTexts
{
    /// <summary>Gives the status of a task.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The text and its tone.</returns>
    public static (string Text, StatusTone Tone) StatusOf(StaffTaskStatus? status) => status switch
    {
        StaffTaskStatus.Done => (AppTexts.Get("Task.Done"), StatusTone.Success),
        StaffTaskStatus.OnReview => (AppTexts.Get("Task.OnReview"), StatusTone.Warning),
        StaffTaskStatus.InProgress => (AppTexts.Get("Task.InProgress"), StatusTone.Accent),
        _ => (AppTexts.Get("Task.New"), StatusTone.Neutral)
    };

    /// <summary>Gives how important a task is.</summary>
    /// <param name="priority">The priority.</param>
    /// <returns>The text and its tone.</returns>
    public static (string Text, StatusTone Tone) PriorityOf(TaskPriority? priority) => priority switch
    {
        TaskPriority.Urgent => (AppTexts.Get("Tasks.Urgent"), StatusTone.Danger),
        TaskPriority.High => (AppTexts.Get("Tasks.High"), StatusTone.Warning),
        _ => (AppTexts.Get("Tasks.Normal"), StatusTone.Neutral)
    };

    /// <summary>Gives how often a task comes back.</summary>
    /// <param name="recurrence">How often.</param>
    /// <returns>The text.</returns>
    public static string RecurrenceOf(TaskRecurrence? recurrence) => recurrence switch
    {
        TaskRecurrence.Daily => AppTexts.Get("Task.Daily"),
        TaskRecurrence.Weekly => AppTexts.Get("Task.Weekly"),
        TaskRecurrence.Monthly => AppTexts.Get("Task.Monthly"),
        _ => AppTexts.Get("Task.Once")
    };

    /// <summary>Gives the group of a task by its term.</summary>
    /// <param name="dueAtUtc">The term.</param>
    /// <param name="now">The present moment where the device is.</param>
    /// <returns>The group.</returns>
    public static TaskTerm TermOf(DateTimeOffset? dueAtUtc, DateTimeOffset now)
    {
        if (dueAtUtc is not { } due || due < now)
            return TaskTerm.Overdue;

        var today = DateOnly.FromDateTime(now.DateTime);
        var day = DateOnly.FromDateTime(due.ToLocalTime().DateTime);
        var sunday = today.AddDays((7 - (int)today.DayOfWeek) % 7);

        return day == today ? TaskTerm.Today : day <= sunday ? TaskTerm.ThisWeek : TaskTerm.Later;
    }

    /// <summary>Gives the name of a group of tasks.</summary>
    /// <param name="term">The group.</param>
    /// <returns>The text.</returns>
    public static string TermName(TaskTerm term) => term switch
    {
        TaskTerm.Overdue => AppTexts.Get("Tasks.Overdue"),
        TaskTerm.Today => AppTexts.Get("Tasks.Today"),
        TaskTerm.ThisWeek => AppTexts.Get("Tasks.ThisWeek"),
        _ => AppTexts.Get("Tasks.Later")
    };

    /// <summary>Gives the term of a task in a list: the time today, the day otherwise.</summary>
    /// <param name="dueAtUtc">The term.</param>
    /// <param name="now">The present moment where the device is.</param>
    /// <returns>The text.</returns>
    public static string ShortDueOf(DateTimeOffset? dueAtUtc, DateTimeOffset now)
    {
        if (dueAtUtc?.ToLocalTime().DateTime is not { } due)
            return string.Empty;

        var today = DateOnly.FromDateTime(now.DateTime);
        var day = DateOnly.FromDateTime(due);

        return day == today ? due.ToString("t", CultureInfo.CurrentCulture) : PathTexts.Short(day, today);
    }

    /// <summary>Gives the term of a task on its page.</summary>
    /// <param name="status">The status.</param>
    /// <param name="dueAtUtc">The term.</param>
    /// <param name="now">The present moment where the device is.</param>
    /// <returns>The text and its tone.</returns>
    public static (string Text, StatusTone Tone) DueOf(StaffTaskStatus? status, DateTimeOffset? dueAtUtc, DateTimeOffset now)
    {
        if (dueAtUtc?.ToLocalTime().DateTime is not { } due)
            return (string.Empty, StatusTone.Neutral);

        var today = DateOnly.FromDateTime(now.DateTime);
        var time = due.ToString("t", CultureInfo.CurrentCulture);
        var text = DateOnly.FromDateTime(due) == today
            ? AppTexts.Format("Task.DueToday", time)
            : AppTexts.Format("Task.DueOn", DayTexts.Of(DateOnly.FromDateTime(due), today), time);

        return (text, status == StaffTaskStatus.Done ? StatusTone.Neutral : TermOf(dueAtUtc, now) switch
        {
            TaskTerm.Overdue => StatusTone.Danger,
            TaskTerm.Today => StatusTone.Warning,
            _ => StatusTone.Neutral
        });
    }
}
