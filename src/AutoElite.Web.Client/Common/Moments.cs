using System.Globalization;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Common;

/// <summary>How the lists of the site write when something happened: today and yesterday by name, other days by date.</summary>
internal static class Moments
{
    /// <summary>
    /// Gives a moment as a list shows it, such as «сегодня, 10:42», «вчера, 18:05», «завтра, 10:00» or «5 дек., 12:30».
    /// </summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="moment">The moment.</param>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The moment in the user's time zone.</returns>
    public static string Short(IStringLocalizer<WebTexts> L, DateTimeOffset moment, TimeProvider time)
    {
        var local = TimeZoneInfo.ConvertTime(moment, time.LocalTimeZone);
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var day = DateOnly.FromDateTime(local.DateTime);
        var clock = local.ToString("t", CultureInfo.CurrentCulture);

        if (day == today)
            return string.Format(CultureInfo.CurrentCulture, L["Moments.Today"], clock);

        if (day == today.AddDays(-1))
            return string.Format(CultureInfo.CurrentCulture, L["Moments.Yesterday"], clock);

        if (day == today.AddDays(1))
            return string.Format(CultureInfo.CurrentCulture, L["Moments.Tomorrow"], clock);

        var date = local.ToString(day.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.CurrentCulture);

        return $"{date}, {clock}";
    }
}
