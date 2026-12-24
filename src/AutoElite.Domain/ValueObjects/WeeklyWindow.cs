namespace AutoElite.Domain.ValueObjects;

/// <summary>A window of an instructor's typical week: a day of the week and the local time a lesson starts.</summary>
public sealed class WeeklyWindow : ValueObject
{
    /// <summary>Gets the day of the week.</summary>
    public DayOfWeek Day { get; private set; }

    /// <summary>Gets the local time the lesson starts, in the time zone of the instructor's branch.</summary>
    public TimeOnly Start { get; private set; }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private WeeklyWindow()
    {
    }

    /// <summary>Creates a window; every day and time of the week is a valid one.</summary>
    /// <param name="day">The day of the week.</param>
    /// <param name="start">The local time the lesson starts.</param>
    /// <returns>The window.</returns>
    public static WeeklyWindow At(DayOfWeek day, TimeOnly start) => new() { Day = day, Start = start };

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Day;
        yield return Start;
    }
}
