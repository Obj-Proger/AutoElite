namespace AutoElite.Web.Schedule;

/// <summary>What an entry of the schedule is.</summary>
internal enum ScheduleKind
{
    /// <summary>A theory lesson of a study group.</summary>
    Theory,

    /// <summary>A driving slot of an instructor, free or booked by a student.</summary>
    Driving,

    /// <summary>An exam of a study group.</summary>
    Exam
}

/// <summary>Where an entry of the schedule stands, which decides how it looks.</summary>
internal enum ScheduleState
{
    /// <summary>A driving slot that a student can still book.</summary>
    Free,

    /// <summary>Planned or booked, and still to take place or to be recorded.</summary>
    Planned,

    /// <summary>It took place and is recorded.</summary>
    Done,

    /// <summary>Cancelled, withdrawn or missed.</summary>
    Off
}

/// <summary>
/// One entry of the week, whatever its kind: a theory lesson, a driving slot or an exam, in the time zone of the user.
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
internal sealed record ScheduleEvent(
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
}

/// <summary>An entry placed in the column of its day, beside the entries it overlaps.</summary>
/// <param name="Event">The entry.</param>
/// <param name="Lane">The lane, from 0, it takes among the entries it overlaps.</param>
/// <param name="Lanes">How many lanes the overlapping entries share.</param>
internal sealed record PlacedEvent(ScheduleEvent Event, int Lane, int Lanes);

/// <summary>Lays out the entries of a day side by side where they overlap, as calendars do.</summary>
internal static class ScheduleLayout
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
