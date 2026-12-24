using System.Globalization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>Days and periods in words, in the language of the application.</summary>
internal static class DayTexts
{
    // Within half a year from now a day without its year means only one day.
    private const int NearDays = 180;

    /// <summary>Gives a day such as «21 января», with the year when it is far away.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text.</returns>
    public static string Of(DateOnly day, DateOnly today) =>
        day.ToString(
            day.Year == today.Year || Math.Abs(day.DayNumber - today.DayNumber) < NearDays ? "d MMMM" : "d MMMM yyyy",
            CultureInfo.CurrentCulture);

    /// <summary>Gives a day of the API such as «21 января», or nothing for no day.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text.</returns>
    public static string Of(Date? day, DateOnly today) => PathTexts.DayOf(day) is { } value ? Of(value, today) : string.Empty;

    /// <summary>Gives a period such as «4–12 октября».</summary>
    /// <param name="from">The first day.</param>
    /// <param name="until">The last day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text.</returns>
    public static string Period(DateOnly from, DateOnly until, DateOnly today)
    {
        if (from == until)
            return Of(until, today);

        return from.Year == until.Year && from.Month == until.Month && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru"
            ? $"{from.Day}–{Of(until, today)}"
            : $"{Of(from, today)} – {Of(until, today)}";
    }

    /// <summary>Gives a month such as «Январь 2027».</summary>
    /// <param name="month">A day of the month.</param>
    /// <returns>The text.</returns>
    public static string Month(DateOnly month)
    {
        var name = month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);

        return string.Concat(name[..1].ToUpper(CultureInfo.CurrentCulture), name[1..]);
    }

    /// <summary>Gives the current day where the device is.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The day.</returns>
    public static DateOnly Today(this TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
}
