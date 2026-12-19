using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>A lesson that the planner lays out: its day and the parts of topics it covers.</summary>
/// <param name="Date">The day of the lesson.</param>
/// <param name="Hours">The academic hours of the lesson.</param>
/// <param name="Parts">The parts of topics, in order.</param>
public sealed record PlannedLesson(DateOnly Date, int Hours, IReadOnlyList<LessonTopicPart> Parts);

/// <summary>What the planner laid out.</summary>
/// <param name="Lessons">The lessons, in order.</param>
/// <param name="SkippedDays">The days of the template skipped as days off of the school.</param>
public sealed record SchedulePlan(IReadOnlyList<PlannedLesson> Lessons, IReadOnlyList<DateOnly> SkippedDays);

/// <summary>
/// Lays out the lessons of a group by its template: on its days of the week from a first day, skipping the school's days
/// off, until the hours of the curriculum run out. The last lesson takes the hours left, if fewer.
/// </summary>
public static class SchedulePlanner
{
    /// <summary>The most lessons one plan may hold, so that a template that never ends is stopped.</summary>
    public const int MaxLessons = 400;

    /// <summary>Lays out the lessons.</summary>
    /// <param name="template">How the group meets.</param>
    /// <param name="firstDay">The earliest day of the first lesson.</param>
    /// <param name="hours">The hours of topics to lay out, in order.</param>
    /// <param name="isDayOff">Tells whether the school rests on a day.</param>
    /// <returns>The plan.</returns>
    public static SchedulePlan Plan(
        GroupScheduleTemplate template, DateOnly firstDay, IReadOnlyList<TopicHour> hours, Func<DateOnly, bool> isDayOff)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(isDayOff);

        var lessons = new List<PlannedLesson>();
        var skipped = new List<DateOnly>();
        var next = 0;
        for (var day = firstDay; next < hours.Count && lessons.Count < MaxLessons; day = day.AddDays(1))
        {
            if (!template.Includes(day.DayOfWeek))
                continue;

            if (isDayOff(day))
            {
                skipped.Add(day);
                continue;
            }

            var take = Math.Min(template.AcademicHours, hours.Count - next);
            lessons.Add(new PlannedLesson(day, take, TopicLayout.PartsOf(hours.Skip(next).Take(take))));
            next += take;
        }

        return new SchedulePlan(lessons, skipped);
    }

    /// <summary>Gives the next day of the template after a day that is not a day off.</summary>
    /// <param name="template">How the group meets.</param>
    /// <param name="after">The day after which to look.</param>
    /// <param name="isDayOff">Tells whether the school rests on a day.</param>
    /// <returns>The next day of a lesson.</returns>
    public static DateOnly NextDay(GroupScheduleTemplate template, DateOnly after, Func<DateOnly, bool> isDayOff)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(isDayOff);

        var day = after.AddDays(1);
        for (var step = 0; step < 366 && (!template.Includes(day.DayOfWeek) || isDayOff(day)); step++)
            day = day.AddDays(1);

        return day;
    }
}
