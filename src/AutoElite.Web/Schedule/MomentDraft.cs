namespace AutoElite.Web.Schedule;

/// <summary>
/// A day and times entered in a form, in the time zone of the user, for a lesson that has a start and an end or for an
/// exam that only has a start.
/// </summary>
public sealed class MomentDraft
{
    /// <summary>Gets or sets the day.</summary>
    public DateOnly? Day { get; set; }

    /// <summary>Gets or sets the time of the start.</summary>
    public TimeOnly? Start { get; set; }

    /// <summary>Gets or sets the time of the end, for a lesson.</summary>
    public TimeOnly? End { get; set; }

    /// <summary>Fills the draft from moments already set, or clears it.</summary>
    /// <param name="start">The start, if there is one.</param>
    /// <param name="end">The end, if there is one.</param>
    /// <param name="zone">The time zone of the user.</param>
    public void Fill(DateTimeOffset? start, DateTimeOffset? end, TimeZoneInfo zone)
    {
        var from = start is { } value ? TimeZoneInfo.ConvertTime(value, zone).DateTime : (DateTime?)null;
        var to = end is { } last ? TimeZoneInfo.ConvertTime(last, zone).DateTime : (DateTime?)null;
        Day = from is { } day ? DateOnly.FromDateTime(day) : null;
        Start = from is { } first ? TimeOnly.FromDateTime(first) : null;
        End = to is { } final ? TimeOnly.FromDateTime(final) : null;
    }

    /// <summary>Gives the start as a moment, if the day and the time of the start are entered.</summary>
    /// <param name="zone">The time zone of the user.</param>
    /// <returns>The start, or <see langword="null"/>.</returns>
    public DateTimeOffset? StartIn(TimeZoneInfo zone) => Day is { } day && Start is { } time ? At(day, time, zone) : null;

    /// <summary>Gives the end as a moment on the day of the start, if the day and the time of the end are entered.</summary>
    /// <param name="zone">The time zone of the user.</param>
    /// <returns>The end, or <see langword="null"/>.</returns>
    public DateTimeOffset? EndIn(TimeZoneInfo zone) => Day is { } day && End is { } time ? At(day, time, zone) : null;

    // A local time of the user as a moment with the offset of their zone on that day.
    private static DateTimeOffset At(DateOnly day, TimeOnly time, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(time, DateTimeKind.Unspecified);

        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
