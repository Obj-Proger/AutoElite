using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>An academic hour of a topic: the unit that the schedule lays out over lessons.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Hour">The hour of the topic, from one.</param>
public readonly record struct TopicHour(Guid TopicId, int Hour);

/// <summary>A topic of the curriculum with its planned academic hours.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Hours">The planned academic hours; a topic without planned hours counts as one.</param>
public readonly record struct PlannedTopic(Guid TopicId, int Hours);

/// <summary>
/// Lays the academic hours of topics out over lessons in order: a topic may take several lessons and a lesson may take
/// several short topics. The same layout shifts the topics when a lesson is cancelled or moved.
/// </summary>
public static class TopicLayout
{
    /// <summary>Gives the hours of topics in the order of the curriculum.</summary>
    /// <param name="topics">The topics in order.</param>
    /// <returns>Every academic hour of every topic, in order.</returns>
    public static IReadOnlyList<TopicHour> HoursOf(IEnumerable<PlannedTopic> topics) =>
        [.. topics.SelectMany(topic => Enumerable.Range(1, Math.Max(1, topic.Hours)).Select(hour => new TopicHour(topic.TopicId, hour)))];

    /// <summary>Gives the hours of topics that the parts of lessons cover, in order.</summary>
    /// <param name="parts">The parts, in order.</param>
    /// <returns>Every academic hour the parts cover, in order.</returns>
    public static IReadOnlyList<TopicHour> HoursOf(IEnumerable<LessonTopicPart> parts) =>
        [.. parts.SelectMany(part => Enumerable.Range(part.FirstHour, part.Hours).Select(hour => new TopicHour(part.TopicId, hour)))];

    /// <summary>Joins hours that follow each other within a topic into parts of lessons.</summary>
    /// <param name="hours">The hours, in order.</param>
    /// <returns>The parts, in order.</returns>
    public static IReadOnlyList<LessonTopicPart> PartsOf(IEnumerable<TopicHour> hours)
    {
        var parts = new List<(Guid TopicId, int First, int Last)>();
        foreach (var hour in hours)
        {
            if (parts.Count > 0 && parts[^1].TopicId == hour.TopicId && parts[^1].Last + 1 == hour.Hour)
                parts[^1] = parts[^1] with { Last = hour.Hour };
            else
                parts.Add((hour.TopicId, hour.Hour, hour.Hour));
        }

        return [.. parts.Select(part => LessonTopicPart.Create(part.TopicId, part.First, part.Last).Value)];
    }

    /// <summary>Lays hours out over lessons of given lengths, in order; hours that do not fit are left over.</summary>
    /// <param name="hours">The hours to lay out, in order.</param>
    /// <param name="lessonHours">The academic hours of each lesson, in order.</param>
    /// <returns>The hours of each lesson, and the hours left over.</returns>
    public static (IReadOnlyList<IReadOnlyList<TopicHour>> Lessons, IReadOnlyList<TopicHour> Left) Lay(
        IReadOnlyList<TopicHour> hours, IReadOnlyList<int> lessonHours)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(lessonHours);

        var lessons = new List<IReadOnlyList<TopicHour>>();
        var next = 0;
        foreach (var length in lessonHours)
        {
            var take = Math.Clamp(hours.Count - next, 0, length);
            lessons.Add([.. hours.Skip(next).Take(take)]);
            next += take;
        }

        return (lessons, [.. hours.Skip(next)]);
    }

    /// <summary>Gives the hours of the curriculum from a topic on, without the hours already covered.</summary>
    /// <param name="topics">The topics in order.</param>
    /// <param name="fromTopicId">The topic to start from, or <see langword="null"/> for the first.</param>
    /// <param name="covered">The hours already covered by lessons held or kept.</param>
    /// <returns>The hours still to lay out, in order.</returns>
    public static IReadOnlyList<TopicHour> Remaining(
        IReadOnlyList<PlannedTopic> topics, Guid? fromTopicId, IReadOnlySet<TopicHour> covered)
    {
        ArgumentNullException.ThrowIfNull(topics);
        ArgumentNullException.ThrowIfNull(covered);

        var start = fromTopicId is { } topicId ? Math.Max(0, topics.ToList().FindIndex(topic => topic.TopicId == topicId)) : 0;

        return [.. HoursOf(topics.Skip(start)).Where(hour => !covered.Contains(hour))];
    }
}
