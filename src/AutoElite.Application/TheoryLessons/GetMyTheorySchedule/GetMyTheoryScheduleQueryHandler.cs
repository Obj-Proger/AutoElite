using AutoElite.Application.Settings;

namespace AutoElite.Application.TheoryLessons.GetMyTheorySchedule;

/// <summary>Checks the period and reads the caller's lessons, with the way into those held online.</summary>
internal sealed class GetMyTheoryScheduleQueryHandler(
    ITheoryLessonQueries lessonQueries, SchoolSettingsProvider settingsProvider, TimeProvider timeProvider, ICurrentUser currentUser)
    : IQueryHandler<GetMyTheoryScheduleQuery, IReadOnlyList<StudentTheoryLessonItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<StudentTheoryLessonItem>>> Handle(
        GetMyTheoryScheduleQuery query, CancellationToken cancellationToken)
    {
        var periodResult = SchedulePeriod.Create(query.FromUtc, query.ToUtc);
        if (periodResult.IsFailure)
            return Result.Failure<IReadOnlyList<StudentTheoryLessonItem>>(periodResult.Error);

        var lessons = await lessonQueries.GetOfStudentAsync(currentUser.GetRequiredUserId(), periodResult.Value, cancellationToken);
        var lead = (await settingsProvider.GetAsync(cancellationToken)).TheoryRules.JoinLeadMinutes;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        return Result.Success<IReadOnlyList<StudentTheoryLessonItem>>([.. lessons.Select(item => Join(item, lead, utcNow))]);
    }

    /// <summary>Keeps the video link of an online lesson only from the time the students may join it until its end.</summary>
    private static StudentTheoryLessonItem Join(StudentTheoryLessonItem item, int lead, DateTime utcNow)
    {
        var lesson = item.Lesson;
        if (lesson.Format != LessonFormat.Online || lesson.Status == TheoryLessonStatus.Cancelled)
            return item with { JoinUrl = null, JoinFromUtc = null };

        var from = lesson.StartUtc.AddMinutes(-lead);

        return item with { JoinUrl = utcNow >= from && utcNow < lesson.EndUtc ? item.JoinUrl : null, JoinFromUtc = from };
    }
}
