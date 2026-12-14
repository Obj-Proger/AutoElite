using System.Globalization;

namespace AutoElite.Web.Catalogs;

/// <summary>
/// The time zones a branch may keep its schedule in: the IANA zones that the browser knows, from the west to the east,
/// each named by its offset from UTC and its identifier, such as UTC+03:00 · Europe/Moscow.
/// </summary>
public static class TimeZones
{
    /// <summary>A time zone to choose, with its identifier and the text of its choice.</summary>
    /// <param name="Id">The IANA identifier of the zone.</param>
    /// <param name="Text">The text of the choice.</param>
    public sealed record Choice(string Id, string Text);

    /// <summary>Gives the zones to choose from, with the given one among them even when the browser does not know it.</summary>
    /// <param name="current">The zone chosen now, if any.</param>
    /// <returns>The zones, from the west to the east and then by identifier.</returns>
    public static IReadOnlyList<Choice> Of(string? current)
    {
        var zones = TimeZoneInfo.GetSystemTimeZones()
            .Where(zone => zone.Id.Contains('/', StringComparison.Ordinal) && !zone.Id.StartsWith("Etc/", StringComparison.Ordinal))
            .OrderBy(zone => zone.BaseUtcOffset)
            .ThenBy(zone => zone.Id, StringComparer.Ordinal)
            .Select(zone => new Choice(zone.Id, TextOf(zone.BaseUtcOffset, zone.Id)))
            .ToList();
        if (!string.IsNullOrWhiteSpace(current) && zones.TrueForAll(zone => zone.Id != current))
            zones.Insert(0, new Choice(current, current));

        return zones;
    }

    private static string TextOf(TimeSpan offset, string id)
    {
        var sign = offset < TimeSpan.Zero ? "−" : "+";

        return string.Create(CultureInfo.InvariantCulture, $"UTC{sign}{offset.Duration():hh\\:mm} · {id}");
    }
}
