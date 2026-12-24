using System.Globalization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Common;

/// <summary>How the cards write a day: with its month in words, and with the year only when the day is far away.</summary>
public static class Days
{
    // Within half a year from now a day without its year means only one day.
    private const int NearDays = 180;

    /// <summary>Gives a day, such as "21 January" or "21 January 2028".</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words.</returns>
    public static string Of(DateOnly day, DateOnly today) =>
        day.ToString(day.Year == today.Year || Math.Abs(day.DayNumber - today.DayNumber) < NearDays ? "d MMMM" : "d MMMM yyyy", CultureInfo.CurrentCulture);

    /// <summary>Gives a day of the API, or nothing for none.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words.</returns>
    public static string Of(Date? day, DateOnly today) =>
        day is { } value ? Of(new DateOnly(value.Year, value.Month, value.Day), today) : string.Empty;

    /// <summary>Gives a period as short as it can be, such as "8–10 December" or "28 December – 4 January".</summary>
    /// <param name="from">The first day.</param>
    /// <param name="until">The last day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words.</returns>
    public static string Period(DateOnly from, DateOnly until, DateOnly today)
    {
        if (from == until)
            return Of(until, today);

        return from.Year == until.Year && from.Month == until.Month && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru"
            ? $"{from.Day}–{Of(until, today)}"
            : $"{Of(from, today)} – {Of(until, today)}";
    }

    /// <summary>Gives the current day of the user.</summary>
    /// <param name="time">The clock.</param>
    /// <returns>The day.</returns>
    public static DateOnly Today(this TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);

        return DateOnly.FromDateTime(time.GetLocalNow().DateTime);
    }
}
