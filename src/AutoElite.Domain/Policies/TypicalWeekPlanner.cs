using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>A time the instructor or the vehicle is taken.</summary>
/// <param name="Time">The time.</param>
/// <param name="IsWithdrawn">Whether it is a window the instructor withdrew: it is not opened again, but blocks nothing else.</param>
/// <param name="IsOwnSlot">Whether it is a slot of the instructor, which may be the very window the week describes.</param>
public sealed record TakenTime(TimeInterval Time, bool IsWithdrawn, bool IsOwnSlot);

/// <summary>A window that is not opened.</summary>
/// <param name="Time">The time of the window.</param>
/// <param name="Reason">Why it is not opened.</param>
public sealed record SkippedWindow(TimeInterval Time, WindowSkipReason Reason);

/// <summary>What opening the windows of a typical week does.</summary>
/// <param name="ToOpen">The windows to open, in order.</param>
/// <param name="Skipped">The windows that are not opened, with the reasons.</param>
/// <param name="AlreadyOpen">How many windows are there already.</param>
public sealed record TypicalWeekPlan(IReadOnlyList<TimeInterval> ToOpen, IReadOnlyList<SkippedWindow> Skipped, int AlreadyOpen);

/// <summary>Lays the windows of a typical week out on the calendar.</summary>
public static class TypicalWeekPlanner
{
    /// <summary>Lays the windows out from one day to another.</summary>
    /// <param name="week">The typical week.</param>
    /// <param name="firstDay">The first local day.</param>
    /// <param name="lastDay">The last local day.</param>
    /// <param name="timeZone">The time zone of the instructor.</param>
    /// <param name="utcNow">The current UTC time; windows that have started are left out.</param>
    /// <param name="taken">The times the instructor or the vehicle is taken, and the windows withdrawn before.</param>
    /// <param name="isDayOff">Tells whether the school rests on a day.</param>
    /// <param name="obstacleOn">
    /// Tells why no lesson can be given on a day although the time is free, such as a vehicle in repair; nothing prevents it
    /// when not given.
    /// </param>
    /// <returns>The windows to open and those skipped.</returns>
    public static TypicalWeekPlan Plan(
        TypicalWeek week,
        DateOnly firstDay,
        DateOnly lastDay,
        TimeZoneInfo timeZone,
        DateTime utcNow,
        IReadOnlyList<TakenTime> taken,
        Func<DateOnly, bool> isDayOff,
        Func<DateOnly, WindowSkipReason?>? obstacleOn = null)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(timeZone);
        ArgumentNullException.ThrowIfNull(taken);
        ArgumentNullException.ThrowIfNull(isDayOff);

        var toOpen = new List<TimeInterval>();
        var skipped = new List<SkippedWindow>();
        var alreadyOpen = 0;
        var length = TimeSpan.FromMinutes(week.LessonMinutes);

        for (var day = firstDay; day <= lastDay; day = day.AddDays(1))
        {
            foreach (var window in week.Windows.Where(window => window.Day == day.DayOfWeek))
            {
                var startUtc = ToUtc(day.ToDateTime(window.Start), timeZone);
                if (startUtc <= utcNow)
                    continue;

                var time = TimeInterval.Create(startUtc, startUtc + length).Value;
                if (taken.Any(item => item is { IsWithdrawn: false, IsOwnSlot: true } && item.Time == time))
                    alreadyOpen++;
                else if (isDayOff(day))
                    skipped.Add(new SkippedWindow(time, WindowSkipReason.DayOff));
                else if (obstacleOn?.Invoke(day) is { } obstacle)
                    skipped.Add(new SkippedWindow(time, obstacle));
                else if (taken.Any(item => !item.IsWithdrawn && item.Time.Overlaps(time)))
                    skipped.Add(new SkippedWindow(time, WindowSkipReason.Busy));
                else if (taken.Any(item => item.IsWithdrawn && item.Time.StartUtc == startUtc))
                    skipped.Add(new SkippedWindow(time, WindowSkipReason.Withdrawn));
                else
                    toOpen.Add(time);
            }
        }

        return new TypicalWeekPlan(toOpen, skipped, alreadyOpen);
    }

    // A time the clocks skip in spring is moved an hour later, to a time that exists.
    private static DateTime ToUtc(DateTime local, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(timeZone.IsInvalidTime(local) ? local.AddHours(1) : local, timeZone);
}
