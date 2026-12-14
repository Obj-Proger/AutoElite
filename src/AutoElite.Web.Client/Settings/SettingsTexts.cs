using System.Globalization;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Settings;

/// <summary>The words of the settings page for spans of time, such as the reminders before a lesson.</summary>
public static class SettingsTexts
{
    /// <summary>The choices of the reminders before a lesson, in minutes, from the latest to the earliest.</summary>
    public static readonly IReadOnlyList<int> ReminderChoices = [15, 30, 60, 120, 180, 360, 720, 1440, 2880, 4320, 10080];

    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    /// <summary>
    /// A span of time in whole days from two days on, else in hours or minutes, such as "24 h", "2 h" or "3 d".
    /// </summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="minutes">The span in minutes.</param>
    /// <returns>The span as the site shows it.</returns>
    public static string Duration(IStringLocalizer<WebTexts> L, int minutes)
    {
        ArgumentNullException.ThrowIfNull(L);

        return minutes switch
        {
            0 => L["Settings.AnyTime"],
            _ when minutes >= 2 * MinutesPerDay && minutes % MinutesPerDay == 0 => string.Format(CultureInfo.CurrentCulture, L["Settings.Days"], minutes / MinutesPerDay),
            _ when minutes % MinutesPerHour == 0 => string.Format(CultureInfo.CurrentCulture, L["Settings.Hours"], minutes / MinutesPerHour),
            _ => string.Format(CultureInfo.CurrentCulture, L["Settings.Minutes"], minutes)
        };
    }
}
