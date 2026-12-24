using System.Globalization;
using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Schedule;

/// <summary>
/// How the site tells of a lesson the student missed: cancelled late or not attended, what it cost, and whether the
/// office has given it back.
/// </summary>
internal static class MissedLessons
{
    /// <summary>Tells whether a booking is a lesson missed, whatever it cost.</summary>
    /// <param name="booking">The booking.</param>
    /// <returns><see langword="true"/> for a late cancellation or a lesson not attended.</returns>
    public static bool IsMissed(DrivingBookingItem booking) =>
        booking.Status == DrivingBookingStatus.NoShow || booking.IsLateCancellation == true;

    /// <summary>Tells whether the hours or the service of a missed lesson can still be given back.</summary>
    /// <param name="booking">The booking.</param>
    /// <returns><see langword="true"/> if it cost something that was not given back.</returns>
    public static bool CanForgive(DrivingBookingItem booking) =>
        booking.ForgivenAtUtc is null && (booking.BurnedHours is > 0 || !string.IsNullOrWhiteSpace(booking.ChargedService));

    /// <summary>Names what happened: a late cancellation or a no-show.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="booking">The booking.</param>
    /// <returns>The name.</returns>
    public static string Name(IStringLocalizer<WebTexts> L, DrivingBookingItem booking) =>
        booking.Status == DrivingBookingStatus.NoShow ? L["Schedule.WasMissed"] : L["Schedule.LateCancellation"];

    /// <summary>Tells what the lesson cost: hours burned, a service charged, nothing, or that it was given back.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="booking">The booking.</param>
    /// <returns>The text.</returns>
    public static string Consequence(IStringLocalizer<WebTexts> L, DrivingBookingItem booking)
    {
        if (booking.ForgivenAtUtc is not null)
            return L["Schedule.Forgiven"];

        if (booking.BurnedHours is > 0 and var hours)
            return string.Format(CultureInfo.CurrentCulture, L["Schedule.Burned"], ScheduleTexts.Number(hours));

        return string.IsNullOrWhiteSpace(booking.ChargedService)
            ? L["Schedule.NoConsequences"]
            : string.Format(CultureInfo.CurrentCulture, L["Schedule.Charged"], booking.ChargedService);
    }
}
