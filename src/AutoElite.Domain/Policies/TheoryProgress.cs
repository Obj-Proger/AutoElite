using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>A theory lesson as it bears on one student.</summary>
/// <param name="StartUtc">When the lesson starts.</param>
/// <param name="IsCancelled">Whether the lesson was cancelled.</param>
/// <param name="Parts">The parts of topics the lesson covers.</param>
/// <param name="WasMember">Whether the student was a member of the lesson's group when it started.</param>
/// <param name="IsCurrentGroup">Whether the lesson is of the student's current group.</param>
/// <param name="Present">Whether the student was marked present, as a member or a guest; <see langword="null"/> if not marked.</param>
public sealed record StudentLesson(
    DateTime StartUtc, bool IsCancelled, IReadOnlyList<LessonTopicPart> Parts, bool WasMember, bool IsCurrentGroup, bool? Present);

/// <summary>Where a student stands on a topic.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Hours">The planned academic hours of the topic.</param>
/// <param name="State">Where the student stands.</param>
/// <param name="AttendedHours">The hours of the topic the student attended.</param>
/// <param name="CoveredHours">The hours of the topic the student's groups went through while they were due.</param>
/// <param name="ScheduledHours">The hours of the topic still ahead in the current group's schedule.</param>
/// <param name="MissedHours">The hours missed and not counted another way.</param>
/// <param name="Credit">How the topic was counted another way, if it was.</param>
/// <param name="NextLessonUtc">When the next lesson of the current group on the topic starts, if one is scheduled.</param>
public sealed record TopicProgress(
    Guid TopicId,
    int Hours,
    TopicState State,
    int AttendedHours,
    int CoveredHours,
    int ScheduledHours,
    int MissedHours,
    TopicCreditKind? Credit,
    DateTime? NextLessonUtc);

/// <summary>Where a student stands on the theory of their course.</summary>
/// <param name="Topics">Each topic, in the order of the curriculum.</param>
/// <param name="PlannedHours">The planned academic hours of the course.</param>
/// <param name="CountedHours">The hours that count for the student: attended, or of topics counted another way.</param>
/// <param name="MissedHours">The hours missed and not counted.</param>
public sealed record TheoryProgress(IReadOnlyList<TopicProgress> Topics, int PlannedHours, int CountedHours, int MissedHours)
{
    /// <summary>Gets the topics missed and not counted: the student's debt of the curriculum.</summary>
    public IReadOnlyList<TopicProgress> Debt => [.. Topics.Where(topic => topic.State == TopicState.Missed)];
}

/// <summary>
/// Works out where a student stands on each topic from the lessons of their groups, their marks and the topics counted
/// another way. An hour of a topic is due once a lesson that covers it has started in a group the student was in, or in
/// their current group at any time, so that topics the new group went through before a transfer become a debt.
/// </summary>
public static class TheoryProgressPolicy
{
    /// <summary>Works out the progress.</summary>
    /// <param name="topics">The topics of the course, in order.</param>
    /// <param name="lessons">The lessons of the student's groups and those they came to as a guest.</param>
    /// <param name="credits">The topics counted another way.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The progress.</returns>
    public static TheoryProgress Evaluate(
        IReadOnlyList<PlannedTopic> topics,
        IReadOnlyList<StudentLesson> lessons,
        IReadOnlyDictionary<Guid, TopicCreditKind> credits,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(topics);
        ArgumentNullException.ThrowIfNull(lessons);
        ArgumentNullException.ThrowIfNull(credits);

        var live = lessons.Where(lesson => !lesson.IsCancelled).ToList();
        var held = live.Where(lesson => lesson.StartUtc <= utcNow).ToList();
        var attended = HoursIn(held.Where(lesson => lesson.Present == true));
        var due = HoursIn(held.Where(lesson => lesson.WasMember || lesson.IsCurrentGroup));
        var ahead = live.Where(lesson => lesson.StartUtc > utcNow && lesson.IsCurrentGroup).OrderBy(lesson => lesson.StartUtc).ToList();
        var scheduled = HoursIn(ahead);

        var progress = topics.Select(topic =>
        {
            bool InPlan(TopicHour hour) => hour.TopicId == topic.TopicId && (topic.Hours == 0 || hour.Hour <= topic.Hours);

            var topicAttended = attended.Where(InPlan).ToHashSet();
            var topicDue = due.Where(InPlan).ToHashSet();
            var topicScheduled = scheduled.Count(InPlan);
            var missed = topicDue.Count(hour => !topicAttended.Contains(hour));
            TopicCreditKind? credit = credits.TryGetValue(topic.TopicId, out var kind) ? kind : null;
            var next = ahead.FirstOrDefault(lesson => lesson.Parts.Any(part => part.TopicId == topic.TopicId))?.StartUtc;

            var attendedAll = topic.Hours > 0
                ? topicAttended.Count >= topic.Hours
                : topicAttended.Count > 0 && missed == 0 && topicScheduled == 0;
            var state = attendedAll ? TopicState.Attended
                : credit is not null ? TopicState.Credited
                : missed > 0 ? TopicState.Missed
                : topicDue.Count > 0 || topicAttended.Count > 0 ? TopicState.InProgress
                : TopicState.Ahead;

            return new TopicProgress(
                topic.TopicId,
                topic.Hours,
                state,
                topicAttended.Count,
                topicDue.Union(topicAttended).Count(),
                topicScheduled,
                state == TopicState.Missed ? missed : 0,
                credit,
                next);
        }).ToList();

        var planned = topics.Sum(topic => topic.Hours);
        var counted = progress.Sum(topic => topic.State == TopicState.Credited ? topic.Hours : Math.Min(topic.Hours, topic.AttendedHours));

        return new TheoryProgress(progress, planned, counted, progress.Sum(topic => topic.MissedHours));
    }

    private static HashSet<TopicHour> HoursIn(IEnumerable<StudentLesson> lessons) =>
        [.. lessons.SelectMany(lesson => TopicLayout.HoursOf(lesson.Parts))];
}

/// <summary>Tells whether the students of a group see the materials of a topic.</summary>
public static class MaterialAccess
{
    /// <summary>Tells whether a student sees the materials of a topic.</summary>
    /// <param name="visibility">The school's rule.</param>
    /// <param name="format">How the student's group learns, or <see langword="null"/> if they are in no group.</param>
    /// <param name="lessonStarted">Whether a lesson of the group on the topic has started.</param>
    /// <param name="openedEarly">Whether the instructor opened the topic to the group.</param>
    /// <param name="state">Where the student stands on the topic.</param>
    /// <returns><see langword="true"/> if the student sees the materials.</returns>
    public static bool IsOpen(MaterialVisibility visibility, GroupFormat? format, bool lessonStarted, bool openedEarly, TopicState state) =>
        visibility == MaterialVisibility.All
        || format == GroupFormat.SelfStudy
        || openedEarly
        || state is TopicState.Missed or TopicState.Credited
        || (visibility == MaterialVisibility.AfterLesson && lessonStarted);
}
