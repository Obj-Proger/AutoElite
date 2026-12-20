namespace AutoElite.Web.Theory;

/// <summary>A lesson in a preview of a change: when it is and the parts of topics it covers.</summary>
/// <param name="When">Its day and time.</param>
/// <param name="Parts">The parts of topics it covers.</param>
public sealed record LessonLine(string When, string Parts);

/// <summary>A lesson as it was and as it becomes after a change of the schedule.</summary>
/// <param name="Before">The lesson as it was, or <see langword="null"/> for one the change adds.</param>
/// <param name="After">The lesson as it becomes, or <see langword="null"/> for one the change cancels.</param>
/// <param name="IsStruck">Whether the lesson is cancelled.</param>
/// <param name="IsAdded">Whether the change adds the lesson.</param>
public sealed record ChangeRow(LessonLine? Before, LessonLine? After, bool IsStruck = false, bool IsAdded = false);
