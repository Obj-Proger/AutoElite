using AutoElite.Application.Courses;
using AutoElite.Application.StudyGroups;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>What a planned lesson overlaps.</summary>
public enum ScheduleConflictKind
{
    /// <summary>A lesson of the same group that stays.</summary>
    Group = 1,

    /// <summary>A lesson the same instructor teaches.</summary>
    Instructor = 2,

    /// <summary>A lesson in the same classroom.</summary>
    Classroom = 3
}

/// <summary>A lesson that a planned or moved lesson overlaps.</summary>
/// <param name="Kind">What they share.</param>
/// <param name="LessonId">The lesson overlapped.</param>
/// <param name="GroupName">Its group.</param>
/// <param name="StartUtc">When it starts.</param>
/// <param name="EndUtc">When it ends.</param>
public sealed record ScheduleConflict(ScheduleConflictKind Kind, Guid LessonId, string GroupName, DateTime StartUtc, DateTime EndUtc);

/// <summary>A lesson a schedule plan lays out.</summary>
/// <param name="Date">Its day, in the school's time zone.</param>
/// <param name="StartUtc">When it starts.</param>
/// <param name="EndUtc">When it ends.</param>
/// <param name="AcademicHours">Its academic hours.</param>
/// <param name="Parts">The parts of topics it covers.</param>
/// <param name="Conflicts">The lessons it overlaps.</param>
public sealed record PlannedLessonItem(
    DateOnly Date, DateTime StartUtc, DateTime EndUtc, int AcademicHours, IReadOnlyList<LessonPartItem> Parts, IReadOnlyList<ScheduleConflict> Conflicts);

/// <summary>A day of the template skipped because the school rests.</summary>
/// <param name="Date">The day.</param>
/// <param name="Name">What the day off is, if named.</param>
public sealed record SkippedDayItem(DateOnly Date, string? Name);

/// <summary>What a schedule plan of a group would do.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="LessonMinutes">The length of a lesson, with the breaks, in minutes.</param>
/// <param name="Lessons">The lessons it lays out.</param>
/// <param name="SkippedDays">The days of the template it skips.</param>
/// <param name="ReplacedLessons">How many scheduled lessons it replaces.</param>
/// <param name="KeptLessons">How many lessons stay as they are: held, marked or before the first day.</param>
/// <param name="LaidHours">The academic hours it lays out.</param>
/// <param name="CoveredHours">The academic hours the lessons that stay cover.</param>
/// <param name="PlannedHours">The academic hours of the topics of the course.</param>
/// <param name="LastDay">The day of the last lesson, if any.</param>
/// <param name="HasConflicts">Whether a lesson overlaps another one; such a plan cannot be applied.</param>
/// <param name="ClassroomCapacity">The capacity of the classroom, if chosen.</param>
/// <param name="StudentCount">How many students the group has.</param>
public sealed record SchedulePreview(
    Guid GroupId,
    int LessonMinutes,
    IReadOnlyList<PlannedLessonItem> Lessons,
    IReadOnlyList<SkippedDayItem> SkippedDays,
    int ReplacedLessons,
    int KeptLessons,
    int LaidHours,
    int CoveredHours,
    int PlannedHours,
    DateOnly? LastDay,
    bool HasConflicts,
    int? ClassroomCapacity,
    int StudentCount)
{
    /// <summary>Gets whether the group has more students than the classroom seats; a warning only.</summary>
    public bool CapacityExceeded => ClassroomCapacity is { } capacity && StudentCount > capacity;
}

/// <summary>How the schedule of a group is to be laid out.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="Days">The days of the week.</param>
/// <param name="StartTime">When the lessons start, in the time zone of the group's branch.</param>
/// <param name="AcademicHours">The academic hours of a lesson.</param>
/// <param name="Format">Whether the lessons are held in person or online.</param>
/// <param name="ClassroomId">The classroom of lessons in person, if chosen.</param>
/// <param name="FirstDay">The earliest day of the first lesson.</param>
/// <param name="FromTopicId">The topic to start from, or <see langword="null"/> for the first topic not yet covered.</param>
public sealed record GroupSchedulePlan(
    Guid GroupId,
    IReadOnlyList<DayOfWeek> Days,
    TimeOnly StartTime,
    int AcademicHours,
    LessonFormat Format,
    Guid? ClassroomId,
    DateOnly FirstDay,
    Guid? FromTopicId);

/// <summary>Shows what laying out the schedule of a group by a template would do.</summary>
/// <param name="Plan">The plan.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record PreviewGroupScheduleQuery(GroupSchedulePlan Plan) : IQuery<SchedulePreview>;

/// <summary>Handles <see cref="PreviewGroupScheduleQuery"/>.</summary>
internal sealed class PreviewGroupScheduleQueryHandler(GroupSchedulePlanner planner) : IQueryHandler<PreviewGroupScheduleQuery, SchedulePreview>
{
    /// <inheritdoc />
    public async Task<Result<SchedulePreview>> Handle(PreviewGroupScheduleQuery query, CancellationToken cancellationToken)
    {
        var worked = await planner.WorkOutAsync(query.Plan, cancellationToken);

        return worked.IsFailure ? Result.Failure<SchedulePreview>(worked.Error) : worked.Value.Preview;
    }
}

/// <summary>
/// Lays out the schedule of a group by a template: replaces its scheduled lessons from the first day on and stores the
/// template. A plan with overlaps is not applied.
/// </summary>
/// <param name="Plan">The plan.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record ApplyGroupScheduleCommand(GroupSchedulePlan Plan) : ICommand<SchedulePreview>;

/// <summary>Handles <see cref="ApplyGroupScheduleCommand"/>.</summary>
internal sealed class ApplyGroupScheduleCommandHandler(GroupSchedulePlanner planner, ITheoryLessonRepository lessonRepository)
    : ICommandHandler<ApplyGroupScheduleCommand, SchedulePreview>
{
    /// <inheritdoc />
    public async Task<Result<SchedulePreview>> Handle(ApplyGroupScheduleCommand command, CancellationToken cancellationToken)
    {
        var worked = await planner.WorkOutAsync(command.Plan, cancellationToken);
        if (worked.IsFailure)
            return Result.Failure<SchedulePreview>(worked.Error);

        var plan = worked.Value;
        if (plan.Preview.HasConflicts)
            return Result.Failure<SchedulePreview>(ApplicationErrors.Theory.PlanHasConflicts);

        foreach (var lesson in plan.Replaced)
            lessonRepository.Remove(lesson);

        foreach (var planned in plan.Preview.Lessons)
        {
            var parts = planned.Parts.Select(part => LessonTopicPart.Create(part.TopicId, part.FirstHour, part.LastHour).Value).ToList();
            var lessonResult = TheoryLesson.Schedule(
                plan.Group, plan.Course, parts, plan.Group.TheoryInstructorId,
                TimeInterval.Create(planned.StartUtc, planned.EndUtc).Value, plan.Setting, plan.UtcNow);
            if (lessonResult.IsFailure)
                return Result.Failure<SchedulePreview>(lessonResult.Error);

            lessonRepository.Add(lessonResult.Value);
        }

        var templateResult = plan.Group.SetTemplate(plan.Template);

        return templateResult.IsFailure ? Result.Failure<SchedulePreview>(templateResult.Error) : plan.Preview;
    }
}

/// <summary>A schedule plan worked out.</summary>
/// <param name="Group">The group.</param>
/// <param name="Course">Its course.</param>
/// <param name="Template">The template.</param>
/// <param name="Setting">Where the lessons are held.</param>
/// <param name="Replaced">The lessons the plan replaces.</param>
/// <param name="Preview">What it does.</param>
/// <param name="UtcNow">The current UTC time.</param>
internal sealed record WorkedPlan(
    StudyGroup Group,
    Course Course,
    GroupScheduleTemplate Template,
    LessonSetting Setting,
    IReadOnlyList<TheoryLesson> Replaced,
    SchedulePreview Preview,
    DateTime UtcNow);

/// <summary>Works out schedule plans of groups.</summary>
internal sealed class GroupSchedulePlanner(
    TheoryAccess access,
    ICourseRepository courseRepository,
    ITheoryLessonRepository lessonRepository,
    IClassroomRepository classroomRepository,
    INonWorkingDayRepository dayRepository,
    IStudyGroupRepository groupRepository,
    SchoolSettingsProviderAccess settings,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    /// <summary>Works out a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The plan worked out, or why it cannot be.</returns>
    public async Task<Result<WorkedPlan>> WorkOutAsync(GroupSchedulePlan plan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var groupResult = await access.GroupAsync(plan.GroupId, cancellationToken);
        if (groupResult.IsFailure)
            return Result.Failure<WorkedPlan>(groupResult.Error);

        var group = groupResult.Value;
        var course = await courseRepository.GetByIdAsync(group.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<WorkedPlan>(ApplicationErrors.NotFound<Course>());

        if (course.Topics.Count == 0 || course.Topics.Any(topic => topic.AcademicHours == 0))
            return Result.Failure<WorkedPlan>(ApplicationErrors.Theory.TopicsNotPlanned);

        if (plan.FromTopicId is { } fromId && course.Topics.All(topic => topic.Id != fromId))
            return Result.Failure<WorkedPlan>(DomainErrors.Course.TopicNotFound);

        var templateResult = GroupScheduleTemplate.Create(plan.Days ?? [], plan.StartTime, plan.AcademicHours, plan.Format, plan.ClassroomId);
        if (templateResult.IsFailure)
            return Result.Failure<WorkedPlan>(templateResult.Error);

        var template = templateResult.Value;
        var classroom = await ClassroomAsync(template, group, cancellationToken);
        if (classroom.IsFailure)
            return Result.Failure<WorkedPlan>(classroom.Error);

        var rules = await settings.RulesAsync(cancellationToken);
        var timeZone = await localTimes.GetTimeZoneAsync(group.BranchId, cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var firstStartUtc = ToUtc(plan.FirstDay, TimeOnly.MinValue, timeZone);

        var lessons = await lessonRepository.GetOfGroupAsync(group.Id, cancellationToken);
        var replaced = lessons.Where(lesson => lesson.IsReplaceable && lesson.Time.StartUtc >= firstStartUtc && lesson.Time.StartUtc > utcNow).ToList();
        var kept = lessons.Where(lesson => lesson.Status != TheoryLessonStatus.Cancelled && !replaced.Contains(lesson)).ToList();

        var topics = course.OrderedTopics.Select(topic => new PlannedTopic(topic.Id, topic.AcademicHours)).ToList();
        var covered = TopicLayout.HoursOf(kept.SelectMany(lesson => lesson.Parts)).ToHashSet();
        var remaining = TopicLayout.Remaining(topics, plan.FromTopicId, covered);
        if (remaining.Count == 0)
            return Result.Failure<WorkedPlan>(ApplicationErrors.Theory.NothingToPlan);

        var daysOff = await dayRepository.GetAsync(plan.FirstDay, null, cancellationToken);
        var laid = SchedulePlanner.Plan(template, plan.FirstDay, remaining, day => daysOff.Any(off => off.Covers(day)));

        var lessonsUtc = laid.Lessons.Select(lesson =>
        {
            var start = ToUtc(lesson.Date, template.StartTime, timeZone);

            return (Planned: lesson, Start: start, End: start + rules.LengthOf(lesson.Hours));
        }).ToList();

        var conflicts = await ConflictsAsync(
            group, template.ClassroomId, [.. lessonsUtc.Select(item => (item.Start, item.End))], replaced, cancellationToken);

        var items = lessonsUtc.Select((item, index) => new PlannedLessonItem(
            item.Planned.Date, item.Start, item.End, item.Planned.Hours, TheoryViews.Parts(item.Planned.Parts, course), conflicts[index])).ToList();

        var preview = new SchedulePreview(
            group.Id,
            (int)rules.LengthOf(template.AcademicHours).TotalMinutes,
            items,
            [.. laid.SkippedDays.Select(day => new SkippedDayItem(day, daysOff.FirstOrDefault(off => off.Covers(day))?.Name))],
            replaced.Count,
            kept.Count,
            items.Sum(item => item.AcademicHours),
            topics.Sum(topic => TopicLayout.HoursOf([topic]).Count(covered.Contains)),
            course.PlannedTopicHours,
            items.Count == 0 ? null : items[^1].Date,
            items.Any(item => item.Conflicts.Count > 0),
            classroom.Value?.Capacity,
            group.Enrollments.Count(enrollment => enrollment.IsCurrent));

        return new WorkedPlan(
            group, course, template, new LessonSetting(template.Format, template.ClassroomId), replaced, preview, utcNow);
    }

    /// <summary>Turns a local day and time of a time zone into UTC.</summary>
    /// <param name="day">The day.</param>
    /// <param name="time">The time.</param>
    /// <param name="timeZone">The time zone.</param>
    /// <returns>The UTC time.</returns>
    public static DateTime ToUtc(DateOnly day, TimeOnly time, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(day.ToDateTime(time), DateTimeKind.Unspecified), timeZone);

    /// <summary>Finds the lessons that each of some times overlaps.</summary>
    /// <param name="group">The group of the lessons.</param>
    /// <param name="classroomId">Their classroom, if any.</param>
    /// <param name="times">The times.</param>
    /// <param name="ignored">The lessons to leave out, such as those replaced or moved.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The overlaps of each time, in order.</returns>
    public async Task<IReadOnlyList<IReadOnlyList<ScheduleConflict>>> ConflictsAsync(
        StudyGroup group,
        Guid? classroomId,
        IReadOnlyList<(DateTime Start, DateTime End)> times,
        IReadOnlyCollection<TheoryLesson> ignored,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(group);
        if (times.Count == 0)
            return [];

        var period = TimeInterval.Create(times.Min(time => time.Start), times.Max(time => time.End)).Value;
        var ignoredIds = ignored.Select(lesson => lesson.Id).ToHashSet();
        var busy = (await lessonRepository.GetBusyAsync(
                period, group.Id, [group.TheoryInstructorId], classroomId is { } id ? [id] : [], cancellationToken))
            .Where(lesson => !ignoredIds.Contains(lesson.Id))
            .ToList();
        var groupNames = new Dictionary<Guid, string> { [group.Id] = group.Name };
        foreach (var groupId in busy.Select(lesson => lesson.GroupId).Distinct().Where(id => !groupNames.ContainsKey(id)))
            groupNames[groupId] = (await groupRepository.GetByIdAsync(groupId, cancellationToken))?.Name ?? string.Empty;

        return
        [
            .. times.Select(time => (IReadOnlyList<ScheduleConflict>)
            [
                .. busy
                    .Where(lesson => lesson.Time.StartUtc < time.End && time.Start < lesson.Time.EndUtc)
                    .Select(lesson => new ScheduleConflict(
                        lesson.GroupId == group.Id ? ScheduleConflictKind.Group
                        : lesson.ClassroomId == classroomId && classroomId is not null ? ScheduleConflictKind.Classroom
                        : ScheduleConflictKind.Instructor,
                        lesson.Id,
                        groupNames[lesson.GroupId],
                        lesson.Time.StartUtc,
                        lesson.Time.EndUtc))
            ])
        ];
    }

    private async Task<Result<Classroom?>> ClassroomAsync(GroupScheduleTemplate template, StudyGroup group, CancellationToken cancellationToken)
    {
        if (template.ClassroomId is not { } classroomId)
            return Result.Success<Classroom?>(null);

        var classroom = await classroomRepository.GetByIdAsync(classroomId, cancellationToken);
        if (classroom is null)
            return Result.Failure<Classroom?>(ApplicationErrors.NotFound<Classroom>());

        if (!classroom.IsActive)
            return Result.Failure<Classroom?>(ApplicationErrors.Theory.ClassroomInactive);

        return group.BranchId is { } branchId && classroom.BranchId != branchId
            ? Result.Failure<Classroom?>(ApplicationErrors.Theory.ClassroomOfAnotherBranch)
            : classroom;
    }
}

/// <summary>Reads the school's rules of the theory.</summary>
internal sealed class SchoolSettingsProviderAccess(Settings.SchoolSettingsProvider settingsProvider)
{
    /// <summary>Gets the rules.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The rules.</returns>
    public async Task<TheoryRules> RulesAsync(CancellationToken cancellationToken) =>
        (await settingsProvider.GetAsync(cancellationToken)).TheoryRules;
}
