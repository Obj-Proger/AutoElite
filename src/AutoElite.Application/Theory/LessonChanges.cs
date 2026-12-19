using AutoElite.Application.Courses;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>A part of a topic a lesson is to cover.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="FirstHour">The first academic hour of the topic.</param>
/// <param name="LastHour">The last academic hour of the topic.</param>
public sealed record LessonPartInput(Guid TopicId, int FirstHour, int LastHour);

/// <summary>Changes the topics a scheduled lesson covers, while no attendance is marked.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="Parts">The parts of topics, in order.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record ChangeLessonTopicsCommand(Guid LessonId, IReadOnlyList<LessonPartInput> Parts) : ICommand;

/// <summary>Handles <see cref="ChangeLessonTopicsCommand"/>.</summary>
internal sealed class ChangeLessonTopicsCommandHandler(TheoryAccess access, ICourseRepository courseRepository)
    : ICommandHandler<ChangeLessonTopicsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ChangeLessonTopicsCommand command, CancellationToken cancellationToken)
    {
        var loaded = await access.LessonAsync(command.LessonId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var (lesson, group) = loaded.Value;
        var course = await courseRepository.GetByIdAsync(group.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure(ApplicationErrors.NotFound<Course>());

        var parts = new List<LessonTopicPart>();
        foreach (var input in command.Parts ?? [])
        {
            var partResult = LessonTopicPart.Create(input.TopicId, input.FirstHour, input.LastHour);
            if (partResult.IsFailure)
                return partResult;

            parts.Add(partResult.Value);
        }

        return lesson.ReplaceParts(course, parts);
    }
}

/// <summary>Changes where a lesson is held: in person in a classroom, or online by its own video link.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="Format">In person or online.</param>
/// <param name="ClassroomId">The classroom of a lesson in person, if chosen.</param>
/// <param name="VideoLink">The lesson's own video link, or <see langword="null"/> for the group's.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record ChangeLessonSettingCommand(Guid LessonId, LessonFormat Format, Guid? ClassroomId, string? VideoLink) : ICommand;

/// <summary>Handles <see cref="ChangeLessonSettingCommand"/>.</summary>
internal sealed class ChangeLessonSettingCommandHandler(
    TheoryAccess access, IClassroomRepository classroomRepository, ITheoryLessonRepository lessonRepository)
    : ICommandHandler<ChangeLessonSettingCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ChangeLessonSettingCommand command, CancellationToken cancellationToken)
    {
        var loaded = await access.LessonAsync(command.LessonId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var (lesson, group) = loaded.Value;
        var classroomId = command.Format == LessonFormat.Online ? null : command.ClassroomId;
        if (classroomId is { } id)
        {
            var classroom = await classroomRepository.GetByIdAsync(id, cancellationToken);
            if (classroom is null)
                return Result.Failure(ApplicationErrors.NotFound<Classroom>());

            if (group.BranchId is { } branchId && classroom.BranchId != branchId)
                return Result.Failure(ApplicationErrors.Theory.ClassroomOfAnotherBranch);

            if (id != lesson.ClassroomId && !classroom.IsActive)
                return Result.Failure(ApplicationErrors.Theory.ClassroomInactive);

            if (await lessonRepository.HasClassroomOverlapAsync(id, lesson.Time, lesson.Id, cancellationToken))
                return Result.Failure(ApplicationErrors.Theory.ClassroomBusy);
        }

        return lesson.ChangeSetting(new LessonSetting(command.Format, classroomId, command.VideoLink));
    }
}

/// <summary>What is done to a lesson.</summary>
public enum LessonChangeKind
{
    /// <summary>The lesson is cancelled.</summary>
    Cancel = 1,

    /// <summary>The lesson is moved to another time.</summary>
    Move = 2
}

/// <summary>A change of a lesson of a group.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="Kind">Cancel or move.</param>
/// <param name="ShiftTopics">
/// Whether the topics move along the following lessons: a cancelled lesson's topics go to the next lessons and a lesson
/// is added at the end by the group's template; a moved lesson's topics keep the order of the schedule.
/// </param>
/// <param name="Reason">Why a lesson is cancelled, if given.</param>
/// <param name="NewStartUtc">When a moved lesson starts.</param>
/// <param name="NewEndUtc">When a moved lesson ends.</param>
public sealed record TheoryLessonChange(
    Guid LessonId, LessonChangeKind Kind, bool ShiftTopics, string? Reason = null, DateTime? NewStartUtc = null, DateTime? NewEndUtc = null);

/// <summary>How a change alters one lesson's topics.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="StartUtc">When it starts, after the change.</param>
/// <param name="EndUtc">When it ends, after the change.</param>
/// <param name="Before">The parts of topics it covers now.</param>
/// <param name="After">The parts of topics it covers after the change.</param>
public sealed record LessonShiftItem(
    Guid LessonId, DateTime StartUtc, DateTime EndUtc, IReadOnlyList<LessonPartItem> Before, IReadOnlyList<LessonPartItem> After);

/// <summary>What a change of a lesson would do.</summary>
/// <param name="LessonId">The lesson changed.</param>
/// <param name="Kind">Cancel or move.</param>
/// <param name="ShiftTopics">Whether the topics move along.</param>
/// <param name="Shifted">The lessons whose topics change.</param>
/// <param name="Added">The lessons added at the end for the topics left over.</param>
/// <param name="Conflicts">What the moved lesson overlaps.</param>
/// <param name="HasConflicts">Whether the change overlaps other lessons; then it cannot be made.</param>
/// <param name="LeftHours">The academic hours left without a lesson when the group has no template to add one by.</param>
public sealed record LessonChangePreview(
    Guid LessonId,
    LessonChangeKind Kind,
    bool ShiftTopics,
    IReadOnlyList<LessonShiftItem> Shifted,
    IReadOnlyList<PlannedLessonItem> Added,
    IReadOnlyList<ScheduleConflict> Conflicts,
    bool HasConflicts,
    int LeftHours);

/// <summary>Shows what cancelling or moving a lesson would do to the schedule.</summary>
/// <param name="Change">The change.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record PreviewTheoryLessonChangeQuery(TheoryLessonChange Change) : IQuery<LessonChangePreview>;

/// <summary>Handles <see cref="PreviewTheoryLessonChangeQuery"/>.</summary>
internal sealed class PreviewTheoryLessonChangeQueryHandler(LessonShifter shifter)
    : IQueryHandler<PreviewTheoryLessonChangeQuery, LessonChangePreview>
{
    /// <inheritdoc />
    public async Task<Result<LessonChangePreview>> Handle(PreviewTheoryLessonChangeQuery query, CancellationToken cancellationToken)
    {
        var worked = await shifter.WorkOutAsync(query.Change, cancellationToken);

        return worked.IsFailure ? Result.Failure<LessonChangePreview>(worked.Error) : worked.Value.Preview;
    }
}

/// <summary>Cancels or moves a lesson, with its topics moving along the following lessons if asked.</summary>
/// <param name="Change">The change.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record ChangeTheoryLessonCommand(TheoryLessonChange Change) : ICommand<LessonChangePreview>;

/// <summary>Handles <see cref="ChangeTheoryLessonCommand"/>.</summary>
internal sealed class ChangeTheoryLessonCommandHandler(LessonShifter shifter, ITheoryLessonRepository lessonRepository)
    : ICommandHandler<ChangeTheoryLessonCommand, LessonChangePreview>
{
    /// <inheritdoc />
    public async Task<Result<LessonChangePreview>> Handle(ChangeTheoryLessonCommand command, CancellationToken cancellationToken)
    {
        var worked = await shifter.WorkOutAsync(command.Change, cancellationToken);
        if (worked.IsFailure)
            return Result.Failure<LessonChangePreview>(worked.Error);

        var change = worked.Value;
        if (change.Preview.HasConflicts)
            return Result.Failure<LessonChangePreview>(ApplicationErrors.TheoryLesson.TimeConflict);

        var result = command.Change.Kind == LessonChangeKind.Cancel
            ? change.Lesson.Cancel(command.Change.Reason, change.UtcNow)
            : change.Lesson.Reschedule(change.NewTime!, change.UtcNow);
        if (result.IsFailure)
            return Result.Failure<LessonChangePreview>(result.Error);

        foreach (var (lesson, parts) in change.NewParts)
        {
            var partsResult = lesson.ReplaceParts(change.Course, parts);
            if (partsResult.IsFailure)
                return Result.Failure<LessonChangePreview>(partsResult.Error);
        }

        foreach (var added in change.Preview.Added)
        {
            var parts = added.Parts.Select(part => LessonTopicPart.Create(part.TopicId, part.FirstHour, part.LastHour).Value).ToList();
            var lessonResult = TheoryLesson.Schedule(
                change.Group, change.Course, parts, change.Lesson.InstructorId,
                TimeInterval.Create(added.StartUtc, added.EndUtc).Value, change.Lesson.Setting, change.UtcNow);
            if (lessonResult.IsFailure)
                return Result.Failure<LessonChangePreview>(lessonResult.Error);

            lessonRepository.Add(lessonResult.Value);
        }

        return change.Preview;
    }
}

/// <summary>A change of a lesson worked out.</summary>
/// <param name="Lesson">The lesson changed.</param>
/// <param name="Group">Its group.</param>
/// <param name="Course">The course.</param>
/// <param name="NewTime">The new time of a moved lesson.</param>
/// <param name="NewParts">The new parts of each lesson whose topics change.</param>
/// <param name="Preview">What the change does.</param>
/// <param name="UtcNow">The current UTC time.</param>
internal sealed record WorkedChange(
    TheoryLesson Lesson,
    StudyGroup Group,
    Course Course,
    TimeInterval? NewTime,
    IReadOnlyList<(TheoryLesson Lesson, IReadOnlyList<LessonTopicPart> Parts)> NewParts,
    LessonChangePreview Preview,
    DateTime UtcNow);

/// <summary>Works out how cancelling or moving a lesson shifts the topics of the following lessons.</summary>
internal sealed class LessonShifter(
    TheoryAccess access,
    ICourseRepository courseRepository,
    ITheoryLessonRepository lessonRepository,
    INonWorkingDayRepository dayRepository,
    GroupSchedulePlanner planner,
    SchoolSettingsProviderAccess settings,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    /// <summary>Works out a change.</summary>
    /// <param name="change">The change.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The change worked out, or why it cannot be made.</returns>
    public async Task<Result<WorkedChange>> WorkOutAsync(TheoryLessonChange change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);

        var loaded = await access.LessonAsync(change.LessonId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<WorkedChange>(loaded.Error);

        var (lesson, group) = loaded.Value;
        var course = await courseRepository.GetByIdAsync(group.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<WorkedChange>(ApplicationErrors.NotFound<Course>());

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        if (lesson.Status != TheoryLessonStatus.Scheduled)
            return Result.Failure<WorkedChange>(DomainErrors.TheoryLesson.NotScheduled);

        TimeInterval? newTime = null;
        if (change.Kind == LessonChangeKind.Move)
        {
            var timeResult = TimeInterval.Create(change.NewStartUtc ?? default, change.NewEndUtc ?? default);
            if (timeResult.IsFailure)
                return Result.Failure<WorkedChange>(timeResult.Error);

            newTime = timeResult.Value;
        }

        var lessons = await lessonRepository.GetOfGroupAsync(group.Id, cancellationToken);
        var worked = change.ShiftTopics
            ? change.Kind == LessonChangeKind.Cancel
                ? await ShiftCancelAsync(lesson, group, course, lessons, utcNow, cancellationToken)
                : ShiftMove(lesson, lessons, newTime!, utcNow)
            : new Shift([], []);
        if (worked.Parts.Any(item => !item.Lesson.IsReplaceable))
            return Result.Failure<WorkedChange>(ApplicationErrors.Theory.NotLaterLessons);

        var conflicts = newTime is null
            ? []
            : (await planner.ConflictsAsync(group, lesson.ClassroomId, [(newTime.StartUtc, newTime.EndUtc)], [lesson], cancellationToken))[0];

        var shifted = worked.Parts
            .Where(item => !item.Parts.SequenceEqual(item.Lesson.Parts))
            .Select(item =>
            {
                var time = item.Lesson == lesson && newTime is not null ? newTime : item.Lesson.Time;

                return new LessonShiftItem(
                    item.Lesson.Id, time.StartUtc, time.EndUtc, TheoryViews.Parts(item.Lesson.Parts, course), TheoryViews.Parts(item.Parts, course));
            })
            .ToList();

        var preview = new LessonChangePreview(
            lesson.Id,
            change.Kind,
            change.ShiftTopics,
            shifted,
            worked.Added,
            conflicts,
            conflicts.Count > 0 || worked.Added.Any(item => item.Conflicts.Count > 0),
            worked.LeftHours);

        return new WorkedChange(
            lesson,
            group,
            course,
            newTime,
            [.. worked.Parts.Where(item => !item.Parts.SequenceEqual(item.Lesson.Parts)).Select(item => (item.Lesson, item.Parts))],
            preview,
            utcNow);
    }

    private static Shift ShiftMove(TheoryLesson lesson, IReadOnlyList<TheoryLesson> lessons, TimeInterval newTime, DateTime utcNow)
    {
        var from = Min(lesson.Time.StartUtc, newTime.StartUtc);
        var affected = lessons
            .Where(item => item.Status == TheoryLessonStatus.Scheduled && item.Time.StartUtc >= from && item.Time.StartUtc > utcNow)
            .Append(lesson)
            .Distinct()
            .ToList();

        // The topics keep the order they had; the lessons take them in their new order.
        var hours = TopicLayout.HoursOf(affected.OrderBy(item => item.Time.StartUtc).SelectMany(item => item.Parts));
        var order = affected.OrderBy(item => item == lesson ? newTime.StartUtc : item.Time.StartUtc).ToList();
        var (laid, _) = TopicLayout.Lay(hours, [.. order.Select(item => item.AcademicHours)]);

        return new Shift([.. order.Select((item, index) => (item, TopicLayout.PartsOf(laid[index])))], []);
    }

    private async Task<Shift> ShiftCancelAsync(
        TheoryLesson lesson,
        StudyGroup group,
        Course course,
        IReadOnlyList<TheoryLesson> lessons,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var following = lessons
            .Where(item => item != lesson && item.Status == TheoryLessonStatus.Scheduled
                && item.Time.StartUtc > lesson.Time.StartUtc && item.Time.StartUtc > utcNow)
            .OrderBy(item => item.Time.StartUtc)
            .ToList();
        var hours = TopicLayout.HoursOf(lesson.Parts.Concat(following.SelectMany(item => item.Parts)));
        var (laid, left) = TopicLayout.Lay(hours, [.. following.Select(item => item.AcademicHours)]);
        var parts = following.Select((item, index) => (item, TopicLayout.PartsOf(laid[index]))).ToList();
        if (left.Count == 0)
            return new Shift(parts, []);

        // The topics left over go to lessons added after the last one: by the group's template, or a week on.
        var rules = await settings.RulesAsync(cancellationToken);
        var timeZone = await localTimes.GetTimeZoneAsync(group.BranchId, cancellationToken);
        var last = following.Count > 0 ? following[^1] : lesson;
        var lastLocal = TimeZoneInfo.ConvertTimeFromUtc(last.Time.StartUtc, timeZone);
        var lastDay = DateOnly.FromDateTime(lastLocal);
        var daysOff = await dayRepository.GetAsync(lastDay, null, cancellationToken);
        bool IsDayOff(DateOnly day) => daysOff.Any(off => off.Covers(day));

        var lessonHours = group.Template?.AcademicHours ?? lesson.AcademicHours;
        var startTime = group.Template?.StartTime ?? TimeOnly.FromDateTime(lastLocal);
        var added = new List<(DateOnly Day, int Hours, IReadOnlyList<LessonTopicPart> Parts)>();
        var day = lastDay;
        for (var next = 0; next < left.Count && added.Count < SchedulePlanner.MaxLessons;)
        {
            day = group.Template is { } template ? SchedulePlanner.NextDay(template, day, IsDayOff) : NextWeek(day, IsDayOff);
            var take = Math.Min(lessonHours, left.Count - next);
            added.Add((day, take, TopicLayout.PartsOf(left.Skip(next).Take(take))));
            next += take;
        }

        var times = added.Select(item =>
        {
            var start = GroupSchedulePlanner.ToUtc(item.Day, startTime, timeZone);

            return (Start: start, End: start + rules.LengthOf(item.Hours));
        }).ToList();
        var conflicts = await planner.ConflictsAsync(group, lesson.ClassroomId, times, [lesson], cancellationToken);

        return new Shift(
            parts,
            [
                .. added.Select((item, index) => new PlannedLessonItem(
                    item.Day, times[index].Start, times[index].End, item.Hours, TheoryViews.Parts(item.Parts, course), conflicts[index]))
            ]);
    }

    private static DateOnly NextWeek(DateOnly day, Func<DateOnly, bool> isDayOff)
    {
        var next = day.AddDays(7);
        for (var step = 0; step < 52 && isDayOff(next); step++)
            next = next.AddDays(7);

        return next;
    }

    private static DateTime Min(DateTime first, DateTime second) => first < second ? first : second;

    /// <summary>The new parts of lessons and the lessons added.</summary>
    /// <param name="Parts">The new parts of each lesson concerned.</param>
    /// <param name="Added">The lessons added.</param>
    /// <param name="LeftHours">The hours left without a lesson.</param>
    private sealed record Shift(
        IReadOnlyList<(TheoryLesson Lesson, IReadOnlyList<LessonTopicPart> Parts)> Parts, IReadOnlyList<PlannedLessonItem> Added, int LeftHours = 0);
}
