namespace AutoElite.Web.Schedule;

/// <summary>What an entry of the schedule is.</summary>
public enum ScheduleKind
{
    /// <summary>A theory lesson of a study group.</summary>
    Theory,

    /// <summary>A driving slot of an instructor, free or booked by a student.</summary>
    Driving,

    /// <summary>An exam of a study group.</summary>
    Exam
}

/// <summary>Where an entry of the schedule stands, which decides how it looks.</summary>
public enum ScheduleState
{
    /// <summary>A driving slot that a student can still book.</summary>
    Free,

    /// <summary>Planned or booked, and still to take place.</summary>
    Planned,

    /// <summary>It is over, and its instructor has yet to record how it went.</summary>
    Awaiting,

    /// <summary>It took place and is recorded.</summary>
    Done,

    /// <summary>Cancelled, withdrawn or missed.</summary>
    Off
}

/// <summary>
/// One entry of the schedule, whatever its kind: a theory lesson, a driving slot or an exam, in the time zone of the user.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Id">The identifier of the lesson, the slot or the exam.</param>
/// <param name="Start">When it starts, local time.</param>
/// <param name="End">When it ends, local time.</param>
/// <param name="Title">What it is about: the topic, the student, or the kind of exam.</param>
/// <param name="Line">Who and where: the group, the instructor, the car.</param>
/// <param name="State">Where it stands.</param>
/// <param name="InstructorId">The instructor who gives it or is responsible for it.</param>
/// <param name="BranchId">The branch it belongs to, if known.</param>
public sealed record ScheduleEvent(
    ScheduleKind Kind,
    Guid Id,
    DateTime Start,
    DateTime End,
    string Title,
    string Line,
    ScheduleState State,
    Guid? InstructorId,
    Guid? BranchId)
{
    /// <summary>Gets the day the entry starts on.</summary>
    public DateOnly Day => DateOnly.FromDateTime(Start);

    /// <summary>Gets the name of the entry in a block of the day, such as the group with the topic of a lesson.</summary>
    public string Heading { get; init; } = Title;

    /// <summary>Gets the name of the entry in a chip of the week, such as the last name of the student.</summary>
    public string Brief { get; init; } = Title;

    /// <summary>Gets what else a block says: where the lesson starts, or how it went.</summary>
    public string? Detail { get; init; }

    /// <summary>Gets the short name of the instructor.</summary>
    public string? Person { get; init; }

    /// <summary>Gets the vehicle of a driving slot.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>Gets the name of the classroom of a theory lesson.</summary>
    public string? Classroom { get; init; }

    /// <summary>Gets the academic hours of a theory lesson.</summary>
    public int AcademicHours { get; init; }

    /// <summary>Gets a value indicating whether the entry is a driving exam, which a driving instructor holds.</summary>
    public bool IsDrivingExam { get; init; }

    /// <summary>Gets a value indicating whether the entry is a lesson or an exam that counts, not free time or a cancelled one.</summary>
    public bool IsBusy => State is not (ScheduleState.Free or ScheduleState.Off);
}

/// <summary>
/// One column of the schedule by the hour, or one row of the week: a person, a vehicle or a classroom on a day of the
/// office, or a day of the instructor's own week.
/// </summary>
/// <param name="Key">What tells the column from the others.</param>
/// <param name="Title">The name of the column.</param>
/// <param name="Caption">What is said under the name, if anything.</param>
/// <param name="Day">The day of the column; in a row of the week, its first day.</param>
/// <param name="Events">The entries of the column.</param>
public sealed record ScheduleColumn(string Key, string Title, string? Caption, DateOnly Day, IReadOnlyList<ScheduleEvent> Events)
{
    /// <summary>Gets a value indicating whether the column is a person, shown with a photo or initials.</summary>
    public bool IsPerson { get; init; }

    /// <summary>Gets the document of the photo of the person.</summary>
    public Guid? PhotoId { get; init; }

    /// <summary>Gets the instructor a new lesson of the column is given to.</summary>
    public Guid? InstructorId { get; init; }

    /// <summary>Gets the vehicle a new lesson of the column takes.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>Gets a value indicating whether a press on the empty time of the column plans a lesson there.</summary>
    public bool CanAdd { get; init; }
}

/// <summary>An empty time of the schedule that the user pressed to plan a lesson.</summary>
/// <param name="Column">The column.</param>
/// <param name="Day">The day.</param>
/// <param name="Start">The time, at half an hour; <see langword="null"/> where a whole day was pressed.</param>
public sealed record SchedulePick(ScheduleColumn Column, DateOnly Day, TimeOnly? Start);

/// <summary>A driving slot dropped on another cell of the week.</summary>
/// <param name="Event">The slot.</param>
/// <param name="Column">The row it is dropped on.</param>
/// <param name="Day">The day it is dropped on.</param>
public sealed record ScheduleDrop(ScheduleEvent Event, ScheduleColumn Column, DateOnly Day);

/// <summary>An entry placed in the column of its day, beside the entries it overlaps.</summary>
/// <param name="Event">The entry.</param>
/// <param name="Lane">The lane, from 0, it takes among the entries it overlaps.</param>
/// <param name="Lanes">How many lanes the overlapping entries share.</param>
public sealed record PlacedEvent(ScheduleEvent Event, int Lane, int Lanes);

/// <summary>Lays out the entries of a day side by side where they overlap, as calendars do.</summary>
public static class ScheduleLayout
{
    /// <summary>Gives each entry of a day a lane, so that entries at the same time stand next to each other.</summary>
    /// <param name="events">The entries of one day.</param>
    /// <returns>The entries with their lanes, the earliest first.</returns>
    public static IReadOnlyList<PlacedEvent> Place(IEnumerable<ScheduleEvent> events)
    {
        var placed = new List<PlacedEvent>();
        var cluster = new List<(ScheduleEvent Event, int Lane)>();
        var laneEnds = new List<DateTime>();
        var clusterEnd = DateTime.MinValue;

        foreach (var entry in events.OrderBy(entry => entry.Start).ThenBy(entry => entry.End))
        {
            // An entry that starts after every entry so far has ended begins a new group of overlapping entries.
            if (cluster.Count > 0 && entry.Start >= clusterEnd)
            {
                Flush();
            }

            var lane = laneEnds.FindIndex(end => end <= entry.Start);
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(entry.End);
            }
            else
            {
                laneEnds[lane] = entry.End;
            }

            cluster.Add((entry, lane));
            clusterEnd = entry.End > clusterEnd ? entry.End : clusterEnd;
        }

        Flush();

        return placed;

        void Flush()
        {
            placed.AddRange(cluster.Select(item => new PlacedEvent(item.Event, item.Lane, laneEnds.Count)));
            cluster.Clear();
            laneEnds.Clear();
            clusterEnd = DateTime.MinValue;
        }
    }
}
