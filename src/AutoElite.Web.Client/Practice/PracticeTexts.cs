using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Schedule;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Practice;

/// <summary>How the site tells of the driving practice of a student: when a lesson is, what a missed one costs and the waiting list.</summary>
internal static class PracticeTexts
{
    /// <summary>Gets the days of a week from Monday, as the site shows it.</summary>
    public static IReadOnlyList<DayOfWeekObject> WeekDays { get; } =
    [
        DayOfWeekObject.Monday, DayOfWeekObject.Tuesday, DayOfWeekObject.Wednesday, DayOfWeekObject.Thursday,
        DayOfWeekObject.Friday, DayOfWeekObject.Saturday, DayOfWeekObject.Sunday
    ];

    /// <summary>Gives the short name of a day, such as «пн».</summary>
    /// <param name="day">The day.</param>
    /// <returns>The name.</returns>
    public static string DayName(DayOfWeekObject day) =>
        CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(Enum.Parse<DayOfWeek>(day.ToString()));

    /// <summary>Gives the day and the times of a window, such as «пт 15 января, 11:00–12:30».</summary>
    /// <param name="slot">The window.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <returns>The text.</returns>
    public static string When(DrivingSlotItem slot, TimeZoneInfo zone)
    {
        if (slot is not { StartUtc: { } start, EndUtc: { } end })
            return string.Empty;

        var from = TimeZoneInfo.ConvertTime(start, zone).DateTime;

        return $"{from.ToString("ddd d MMMM", CultureInfo.CurrentCulture)}, {ScheduleTexts.Hours(from, TimeZoneInfo.ConvertTime(end, zone).DateTime)}";
    }

    /// <summary>Tells until when a lesson is cancelled for free and what a later cancellation costs.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="practice">The practice of the student with the rules of the school.</param>
    /// <param name="start">When the lesson starts.</param>
    /// <param name="now">The current moment.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <returns>The text, or <see langword="null"/> where a cancellation never costs anything.</returns>
    public static string? CancellationTerms(
        IStringLocalizer<WebTexts> L, ContractPractice practice, DateTimeOffset start, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (practice.MissedLesson is null or MissedLessonConsequence.Nothing)
            return null;

        var deadline = TimeZoneInfo.ConvertTime(start.AddHours(-(practice.FreeCancellationHours ?? 0)), zone);
        var cost = Cost(L, practice);

        return deadline <= now
            ? string.Format(CultureInfo.CurrentCulture, L["Booking.NoFreeCancellation"], cost)
            : string.Format(CultureInfo.CurrentCulture, L["Booking.FreeUntil"], deadline.ToString("ddd d MMMM, HH:mm", CultureInfo.CurrentCulture), cost);
    }

    /// <summary>Tells whether cancelling a lesson now costs the student something.</summary>
    /// <param name="practice">The practice of the student with the rules of the school.</param>
    /// <param name="start">When the lesson starts.</param>
    /// <param name="now">The current moment.</param>
    /// <returns><see langword="true"/> if the free time to cancel is over.</returns>
    public static bool IsLate(ContractPractice? practice, DateTimeOffset start, DateTimeOffset now) =>
        practice?.MissedLesson is not (null or MissedLessonConsequence.Nothing) && start.AddHours(-(practice.FreeCancellationHours ?? 0)) <= now;

    /// <summary>Tells what a missed lesson costs: the hours, or the service with its price.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="practice">The practice of the student with the rules of the school.</param>
    /// <returns>The text.</returns>
    public static string Cost(IStringLocalizer<WebTexts> L, ContractPractice practice) =>
        practice.MissedLesson == MissedLessonConsequence.ChargeService
            ? string.Format(CultureInfo.CurrentCulture, L["Booking.CostService"], practice.MissedLessonService, Contracts.ContractTexts.Sum(practice.MissedLessonPrice, practice.Currency))
            : L["Booking.CostHours"];

    /// <summary>Tells what a student waits for, such as «пн, ср, сб · 17:00–21:00 · до 31 января».</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="waiting">The entry of the waiting list.</param>
    /// <returns>The text.</returns>
    public static string WaitingFor(IStringLocalizer<WebTexts> L, WaitingListItem waiting)
    {
        var days = WeekDays.Where(day => waiting.Days?.Contains(day) == true).ToList();
        var parts = new List<string> { days.Count is 0 or 7 ? L["Waiting.AnyDay"].Value : string.Join(", ", days.Select(DayName)) };
        if (waiting is { FromTime: { } from, ToTime: { } to })
            parts.Add($"{from.Hour:00}:{from.Minute:00}–{to.Hour:00}:{to.Minute:00}");

        if (waiting.UntilDate is { } until)
            parts.Add(string.Format(CultureInfo.CurrentCulture, L["Waiting.Until"], new DateTime(until.Year, until.Month, until.Day).ToString("d MMMM", CultureInfo.CurrentCulture)));

        parts.Add(waiting.InstructorName is { Length: > 0 } name ? ScheduleTexts.ShortName(name) : L["Waiting.AnyInstructor"].Value);

        return string.Join(" · ", parts);
    }
}
