namespace AutoElite.Mobile.Pages;

/// <summary>A lesson on the home page or in the schedule, ready to show.</summary>
public sealed class ScheduleEntry
{
    /// <summary>Gets the kind of the lesson: driving or theory.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets the kind of the lesson for its colour in the schedule.</summary>
    public ScheduleCategory Category { get; init; }

    /// <summary>Gets what the lesson is: the vehicle of a driving lesson, the topic of a theory lesson.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the day and the time of the lesson, in the time zone of the device.</summary>
    public required string Time { get; init; }

    /// <summary>Gets the instructor and the place or the group.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the state of the lesson when it is not simply ahead, such as cancelled or completed.</summary>
    public string? Status { get; init; }

    /// <summary>Gets a value indicating whether the lesson has a state to show.</summary>
    public bool HasStatus => Status is not null;

    /// <summary>Gets what the user can do with the lesson, such as cancel its booking or complete it.</summary>
    public IReadOnlyList<EntryAction> Actions { get; init; } = [];

    /// <summary>Gets the address of the place of a driving lesson, for the way to it, if it has one.</summary>
    internal string? Address { get; init; }

    /// <summary>Gets the start of the lesson, by which the schedule is ordered and placed.</summary>
    internal DateTimeOffset Start { get; init; }

    /// <summary>Gets the end of the lesson, which gives its height in the schedule.</summary>
    internal DateTimeOffset End { get; init; }

    /// <summary>
    /// Gets the instructor who gives the lesson and their name, by which a manager narrows the schedule to one of them;
    /// <see langword="null"/> for an exam.
    /// </summary>
    internal (Guid Id, string Name)? Instructor { get; init; }

    /// <summary>Gets the link to the place on a map, if the school gave one; it opens in the place of the address.</summary>
    internal string? MapLink { get; init; }

    /// <summary>Gets a value indicating whether the lesson is over and recorded, which the schedule shows dimmed.</summary>
    internal bool IsDone { get; init; }

    /// <summary>Gets a value indicating whether the lesson has started and waits for the instructor to record it.</summary>
    internal bool AwaitsRecord { get; init; }

    /// <summary>Gets the line under the title in the list of a day, such as the place, when it is not the details.</summary>
    internal string? Line { get; init; }

    /// <summary>Gets the title in the schedule when it needs no kind before it, such as the name of the student.</summary>
    internal string? Heading { get; init; }
}
