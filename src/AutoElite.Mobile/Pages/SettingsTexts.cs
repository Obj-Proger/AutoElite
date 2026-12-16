using System.Globalization;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>The choices of the settings of the school and how they read: durations, currencies and time zones.</summary>
internal static class SettingsTexts
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    /// <summary>Gets the choices of the time before a lesson until which a student may cancel it, in minutes.</summary>
    public static IReadOnlyList<int> NoticeChoices { get; } = [0, 60, 120, 180, 360, 720, 1440, 2160, 2880, 4320];

    /// <summary>Gets the choices of the time before a lesson when its participants are reminded, in minutes.</summary>
    public static IReadOnlyList<int> ReminderChoices { get; } = [15, 30, 60, 120, 180, 360, 720, 1440, 2880, 4320, 10080];

    /// <summary>
    /// Gets the codes of the currencies the school can choose, the rouble and the currencies of the neighbouring
    /// countries first.
    /// </summary>
    public static IReadOnlyList<string> Currencies { get; } =
    [
        "RUB", "BYN", "KZT", "UZS", "KGS", "TJS", "TMT", "AMD", "AZN", "GEL", "MDL", "UAH",
        "USD", "EUR", "GBP", "CHF", "CNY", "TRY", "AED", "JPY", "KRW"
    ];

    /// <summary>Tells a duration in the shortest whole unit, such as «24 ч» or «2 сут.».</summary>
    /// <param name="minutes">The duration in minutes.</param>
    /// <returns>The duration in words.</returns>
    public static string Duration(int minutes) => minutes switch
    {
        0 => AppTexts.Get("Settings.AnyTime"),
        _ when minutes >= 2 * MinutesPerDay && minutes % MinutesPerDay == 0 => AppTexts.Format("Settings.Days", minutes / MinutesPerDay),
        _ when minutes % MinutesPerHour == 0 => AppTexts.Format("Settings.Hours", minutes / MinutesPerHour),
        _ => AppTexts.Format("Settings.Minutes", minutes)
    };

    /// <summary>Gives the choices of a list with the current value among them, in order, when it is not one of them.</summary>
    /// <param name="choices">The choices.</param>
    /// <param name="current">The current value.</param>
    /// <returns>The choices.</returns>
    public static IReadOnlyList<int> WithCurrent(IReadOnlyList<int> choices, int current) =>
        choices.Contains(current) ? choices : [.. choices.Append(current).Order()];

    /// <summary>Gives the time zones of the device with the current one among them, ordered by their offset.</summary>
    /// <param name="current">The time zone of the school, by its identifier.</param>
    /// <returns>The identifiers of the time zones.</returns>
    public static IReadOnlyList<string> TimeZones(string? current)
    {
        var zones = TimeZoneInfo.GetSystemTimeZones()
            .Where(zone => zone.Id.Contains('/', StringComparison.Ordinal) || zone.Id == "UTC")
            .OrderBy(zone => zone.BaseUtcOffset)
            .ThenBy(zone => zone.Id, StringComparer.Ordinal)
            .Select(zone => zone.Id)
            .ToList();
        if (!string.IsNullOrWhiteSpace(current) && !zones.Contains(current))
            zones.Insert(0, current);

        return zones;
    }

    /// <summary>Tells a time zone with its offset now, such as «UTC+03:00 · Europe/Moscow».</summary>
    /// <param name="id">The identifier of the time zone.</param>
    /// <returns>The time zone in words.</returns>
    public static string TimeZone(string id)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
            return id;

        var offset = zone.GetUtcOffset(DateTimeOffset.UtcNow);
        var sign = offset < TimeSpan.Zero ? "-" : "+";

        return string.Create(CultureInfo.InvariantCulture, $"UTC{sign}{offset.Duration():hh\\:mm} · {id}");
    }
}
