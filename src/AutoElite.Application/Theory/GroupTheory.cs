using AutoElite.Application.Contracts;
using AutoElite.Application.Courses;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>How a group meets each week.</summary>
/// <param name="Days">The days of the week, from Monday.</param>
/// <param name="StartTime">When the lessons start, in the school's time zone.</param>
/// <param name="AcademicHours">The academic hours of a lesson.</param>
/// <param name="Format">Whether the lessons are held in person or online.</param>
/// <param name="ClassroomId">The classroom of lessons in person, if chosen.</param>
public sealed record GroupTemplateItem(
    IReadOnlyList<DayOfWeek> Days, TimeOnly StartTime, int AcademicHours, LessonFormat Format, Guid? ClassroomId)
{
    /// <summary>Reads a template.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The item, or <see langword="null"/> for none.</returns>
    public static GroupTemplateItem? From(GroupScheduleTemplate? template) =>
        template is null ? null : new(template.Days, template.StartTime, template.AcademicHours, template.Format, template.ClassroomId);
}

/// <summary>A topic of a group's programme.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Position">Its position in the curriculum.</param>
/// <param name="Title">Its title.</param>
/// <param name="Hours">Its planned academic hours.</param>
/// <param name="HeldHours">The hours held.</param>
/// <param name="ScheduledHours">The hours still ahead in the schedule.</param>
/// <param name="UnscheduledHours">The hours neither held nor scheduled.</param>
/// <param name="OpenedEarly">Whether the instructor opened its materials to the group.</param>
/// <param name="VisibleToStudents">Whether the members see its materials.</param>
public sealed record GroupTopicItem(
    Guid TopicId, int Position, string Title, int Hours, int HeldHours, int ScheduledHours, int UnscheduledHours, bool OpenedEarly,
    bool VisibleToStudents);

/// <summary>A lesson of a group.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="StartUtc">When it starts.</param>
/// <param name="EndUtc">When it ends.</param>
/// <param name="Status">Its status.</param>
/// <param name="Format">Whether it is held in person or online.</param>
/// <param name="ClassroomId">The classroom, if chosen.</param>
/// <param name="ClassroomName">The name of the classroom.</param>
/// <param name="VideoLink">The video link of the lesson itself, if it has its own.</param>
/// <param name="InstructorId">The instructor who teaches it.</param>
/// <param name="InstructorName">The instructor's name.</param>
/// <param name="Parts">The parts of topics it covers.</param>
/// <param name="AcademicHours">Its academic hours.</param>
/// <param name="IsReplaceable">Whether a new schedule may replace it: scheduled, with no attendance marked.</param>
/// <param name="PresentCount">How many students were marked present.</param>
/// <param name="GuestCount">How many guests come to it.</param>
/// <param name="CancellationReason">Why it was cancelled, if it was.</param>
public sealed record GroupLessonItem(
    Guid LessonId,
    DateTime StartUtc,
    DateTime EndUtc,
    TheoryLessonStatus Status,
    LessonFormat Format,
    Guid? ClassroomId,
    string? ClassroomName,
    string? VideoLink,
    Guid InstructorId,
    string InstructorName,
    IReadOnlyList<LessonPartItem> Parts,
    int AcademicHours,
    bool IsReplaceable,
    int PresentCount,
    int GuestCount,
    string? CancellationReason);

/// <summary>A student of a group, or a guest of its lessons, with where they stand.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="StudentName">The student's name.</param>
/// <param name="IsGuest">Whether the student comes only as a guest.</param>
/// <param name="CountedHours">The hours that count for the student.</param>
/// <param name="PlannedHours">The planned hours of the course.</param>
/// <param name="DebtTopics">How many topics the student owes.</param>
/// <param name="CreditedTopics">How many topics were counted another way.</param>
/// <param name="TransferredFromGroupName">The group the student was transferred from, if they were.</param>
/// <param name="EnrolledAtUtc">When the student joined the group, or came as a guest.</param>
/// <param name="GuestTopics">For a guest, the topics of the lesson they come to.</param>
public sealed record GroupMemberItem(
    Guid ContractId,
    string StudentName,
    bool IsGuest,
    int CountedHours,
    int PlannedHours,
    int DebtTopics,
    int CreditedTopics,
    string? TransferredFromGroupName,
    DateTime EnrolledAtUtc,
    string? GuestTopics);

/// <summary>The theory of a group: its programme by academic hours, lessons and students.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="Name">Its name.</param>
/// <param name="CourseId">Its course.</param>
/// <param name="CourseName">The name of the course.</param>
/// <param name="BranchId">Its branch.</param>
/// <param name="TheoryInstructorId">Its theory instructor.</param>
/// <param name="Capacity">How many students it holds.</param>
/// <param name="Format">How it learns.</param>
/// <param name="VideoLink">Its permanent video link, if any.</param>
/// <param name="Template">How it meets each week, if set.</param>
/// <param name="CourseTheoryHours">The theory hours of the course.</param>
/// <param name="PlannedHours">The academic hours of the topics.</param>
/// <param name="HeldHours">The hours held.</param>
/// <param name="ScheduledHours">The hours still ahead in the schedule.</param>
/// <param name="UnscheduledHours">The hours neither held nor scheduled.</param>
/// <param name="TopicsPlanned">Whether every topic has its academic hours.</param>
/// <param name="MaterialVisibility">When students see materials, by the school's rule.</param>
/// <param name="Topics">The topics, in order.</param>
/// <param name="Lessons">The lessons, in order.</param>
/// <param name="Members">The students and the guests.</param>
public sealed record GroupTheoryDetails(
    Guid GroupId,
    string Name,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    Guid TheoryInstructorId,
    int Capacity,
    GroupFormat Format,
    string? VideoLink,
    GroupTemplateItem? Template,
    int CourseTheoryHours,
    int PlannedHours,
    int HeldHours,
    int ScheduledHours,
    int UnscheduledHours,
    bool TopicsPlanned,
    MaterialVisibility MaterialVisibility,
    IReadOnlyList<GroupTopicItem> Topics,
    IReadOnlyList<GroupLessonItem> Lessons,
    IReadOnlyList<GroupMemberItem> Members);

/// <summary>Gets the theory of a group.</summary>
/// <param name="GroupId">The group.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record GetGroupTheoryQuery(Guid GroupId) : IQuery<GroupTheoryDetails>;

/// <summary>Handles <see cref="GetGroupTheoryQuery"/>.</summary>
internal sealed class GetGroupTheoryQueryHandler(
    TheoryAccess access,
    ICourseRepository courseRepository,
    ITheoryLessonRepository lessonRepository,
    IContractRepository contractRepository,
    TheoryBooks books,
    TheoryViews views)
    : IQueryHandler<GetGroupTheoryQuery, GroupTheoryDetails>
{
    /// <inheritdoc />
    public async Task<Result<GroupTheoryDetails>> Handle(GetGroupTheoryQuery query, CancellationToken cancellationToken)
    {
        var groupResult = await access.GroupAsync(query.GroupId, cancellationToken);
        if (groupResult.IsFailure)
            return Result.Failure<GroupTheoryDetails>(groupResult.Error);

        var group = groupResult.Value;
        var course = await courseRepository.GetByIdAsync(group.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<GroupTheoryDetails>(ApplicationErrors.NotFound<Course>());

        var lessons = await lessonRepository.GetOfGroupAsync(group.Id, cancellationToken);
        var memberIds = group.Enrollments.Where(enrollment => enrollment.IsCurrent).Select(enrollment => enrollment.ContractId).ToList();
        var guestIds = lessons.SelectMany(lesson => lesson.Guests).Select(guest => guest.ContractId).Distinct()
            .Where(id => !memberIds.Contains(id)).ToList();
        var book = await books.LoadAsync(course, [.. memberIds, .. guestIds], cancellationToken);

        var classroomNames = await views.ClassroomNamesAsync(cancellationToken);
        var contracts = (await contractRepository.GetByIdsAsync([.. memberIds, .. guestIds], cancellationToken)).ToDictionary(contract => contract.Id);
        var names = await views.UserNamesAsync(
            contracts.Values.Select(contract => contract.StudentId).Concat(lessons.Select(lesson => lesson.InstructorId)), cancellationToken);
        var groupNames = book.Groups.ToDictionary(item => item.Id, item => item.Name);

        var programme = GroupProgramme.Of(course, lessons, book.UtcNow);
        var topics = course.OrderedTopics.Select(topic =>
        {
            var hours = programme.Topics[topic.Id];
            var started = lessons.Any(lesson => lesson.Status != TheoryLessonStatus.Cancelled
                && lesson.Time.StartUtc <= book.UtcNow && lesson.Parts.Any(part => part.TopicId == topic.Id));

            return new GroupTopicItem(
                topic.Id, topic.Position, topic.Title, topic.AcademicHours, hours.Held, hours.Scheduled, hours.Unscheduled,
                group.IsOpened(topic.Id),
                MaterialAccess.IsOpen(book.Rules.MaterialVisibility, group.Format, started, group.IsOpened(topic.Id), TopicState.Ahead));
        }).ToList();

        var lessonItems = lessons.Select(lesson => new GroupLessonItem(
            lesson.Id,
            lesson.Time.StartUtc,
            lesson.Time.EndUtc,
            lesson.Status,
            lesson.Format,
            lesson.ClassroomId,
            lesson.ClassroomId is { } classroomId ? classroomNames.GetValueOrDefault(classroomId) : null,
            lesson.VideoLink,
            lesson.InstructorId,
            names.GetValueOrDefault(lesson.InstructorId) ?? string.Empty,
            TheoryViews.Parts(lesson.Parts, course),
            lesson.AcademicHours,
            lesson.IsReplaceable,
            lesson.Attendance.Count(mark => mark.IsPresent),
            lesson.Guests.Count,
            lesson.CancellationReason)).ToList();

        var members = group.Enrollments.Where(enrollment => enrollment.IsCurrent)
            .Select(enrollment => Member(book, enrollment.ContractId, contracts, names, false, enrollment.EnrolledAtUtc,
                enrollment.TransferredFromGroupId is { } fromId ? groupNames.GetValueOrDefault(fromId) : null, null))
            .OrderBy(member => member.StudentName, StringComparer.CurrentCulture)
            .Concat(lessons
                .SelectMany(lesson => lesson.Guests.Where(guest => guestIds.Contains(guest.ContractId)).Select(guest => (lesson, guest)))
                .OrderByDescending(item => item.lesson.Time.StartUtc)
                .DistinctBy(item => item.guest.ContractId)
                .Select(item => Member(book, item.guest.ContractId, contracts, names, true, item.lesson.Time.StartUtc,
                    groupNames.GetValueOrDefault(book.For(item.guest.ContractId).CurrentGroup?.Id ?? Guid.Empty),
                    string.Join(", ", TheoryViews.Parts(item.lesson.Parts, course).Select(part => part.Title))))
            )
            .ToList();

        return new GroupTheoryDetails(
            group.Id,
            group.Name,
            course.Id,
            course.Name,
            group.BranchId,
            group.TheoryInstructorId,
            group.Capacity,
            group.Format,
            group.VideoLink,
            GroupTemplateItem.From(group.Template),
            course.TheoryHours,
            course.PlannedTopicHours,
            programme.Held,
            programme.Scheduled,
            programme.Unscheduled,
            course.Topics.Count > 0 && course.Topics.All(topic => topic.AcademicHours > 0),
            book.Rules.MaterialVisibility,
            topics,
            lessonItems,
            members);
    }

    private static GroupMemberItem Member(
        TheoryBook book,
        Guid contractId,
        Dictionary<Guid, Contract> contracts,
        IReadOnlyDictionary<Guid, string> names,
        bool isGuest,
        DateTime since,
        string? otherGroupName,
        string? guestTopics)
    {
        var theory = book.For(contractId);
        var name = contracts.TryGetValue(contractId, out var contract) ? names.GetValueOrDefault(contract.StudentId) : null;

        return new GroupMemberItem(
            contractId,
            name ?? string.Empty,
            isGuest,
            theory.Progress.CountedHours,
            theory.Progress.PlannedHours,
            theory.Progress.Debt.Count,
            theory.Credits.Count,
            otherGroupName,
            since,
            guestTopics);
    }
}

/// <summary>How many academic hours of a topic a group held, has scheduled and has left out.</summary>
/// <param name="Held">The hours held.</param>
/// <param name="Scheduled">The hours still ahead.</param>
/// <param name="Unscheduled">The hours neither held nor scheduled.</param>
internal sealed record TopicHours(int Held, int Scheduled, int Unscheduled);

/// <summary>The programme of a group counted in academic hours.</summary>
/// <param name="Topics">The hours of each topic.</param>
/// <param name="Held">The hours held.</param>
/// <param name="Scheduled">The hours still ahead.</param>
/// <param name="Unscheduled">The hours neither held nor scheduled.</param>
internal sealed record GroupProgramme(IReadOnlyDictionary<Guid, TopicHours> Topics, int Held, int Scheduled, int Unscheduled)
{
    /// <summary>Counts the programme of a group.</summary>
    /// <param name="course">The course.</param>
    /// <param name="lessons">The group's lessons.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The programme.</returns>
    public static GroupProgramme Of(Course course, IReadOnlyList<TheoryLesson> lessons, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(lessons);

        var live = lessons.Where(lesson => lesson.Status != TheoryLessonStatus.Cancelled).ToList();
        var held = TopicLayout.HoursOf(live.Where(lesson => lesson.Time.StartUtc <= utcNow).SelectMany(lesson => lesson.Parts)).ToHashSet();
        var ahead = TopicLayout.HoursOf(live.Where(lesson => lesson.Time.StartUtc > utcNow).SelectMany(lesson => lesson.Parts)).ToHashSet();
        ahead.ExceptWith(held);

        var topics = new Dictionary<Guid, TopicHours>();
        foreach (var topic in course.Topics)
        {
            var plan = TopicLayout.HoursOf([new PlannedTopic(topic.Id, topic.AcademicHours)]);
            var topicHeld = plan.Count(held.Contains);
            var topicAhead = plan.Count(ahead.Contains);
            topics[topic.Id] = new TopicHours(topicHeld, topicAhead, topic.AcademicHours == 0 ? 0 : plan.Count - topicHeld - topicAhead);
        }

        return new GroupProgramme(
            topics,
            topics.Values.Sum(hours => hours.Held),
            topics.Values.Sum(hours => hours.Scheduled),
            topics.Values.Sum(hours => hours.Unscheduled));
    }
}

/// <summary>Sets how a group learns and its permanent video link.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="Format">How the group learns.</param>
/// <param name="VideoLink">The video link of an online group, if any.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record SetGroupTheoryFormatCommand(Guid GroupId, GroupFormat Format, string? VideoLink) : ICommand;

/// <summary>Handles <see cref="SetGroupTheoryFormatCommand"/>.</summary>
internal sealed class SetGroupTheoryFormatCommandHandler(TheoryAccess access) : ICommandHandler<SetGroupTheoryFormatCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetGroupTheoryFormatCommand command, CancellationToken cancellationToken)
    {
        var groupResult = await access.GroupAsync(command.GroupId, cancellationToken);

        return groupResult.IsFailure ? groupResult : groupResult.Value.SetTheoryFormat(command.Format, command.VideoLink);
    }
}

/// <summary>Opens the materials of topics to a group before their lessons.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="TopicIds">The topics; empty for every topic of the course.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record OpenGroupTopicsCommand(Guid GroupId, IReadOnlyList<Guid>? TopicIds) : ICommand;

/// <summary>Handles <see cref="OpenGroupTopicsCommand"/>.</summary>
internal sealed class OpenGroupTopicsCommandHandler(
    TheoryAccess access, ICourseRepository courseRepository, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<OpenGroupTopicsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(OpenGroupTopicsCommand command, CancellationToken cancellationToken)
    {
        var groupResult = await access.GroupAsync(command.GroupId, cancellationToken);
        if (groupResult.IsFailure)
            return groupResult;

        var group = groupResult.Value;
        var course = await courseRepository.GetByIdAsync(group.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure(ApplicationErrors.NotFound<Course>());

        IReadOnlyCollection<Guid> topicIds = command.TopicIds is { Count: > 0 } ids
            ? ids
            : [.. course.Topics.Where(topic => !group.IsOpened(topic.Id)).Select(topic => topic.Id)];

        return topicIds.Count == 0
            ? Result.Success()
            : group.OpenTopics(course, topicIds, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}

/// <summary>Closes again a topic opened to a group early; the school's rule decides again when students see it.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="TopicId">The topic.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record CloseGroupTopicCommand(Guid GroupId, Guid TopicId) : ICommand;

/// <summary>Handles <see cref="CloseGroupTopicCommand"/>.</summary>
internal sealed class CloseGroupTopicCommandHandler(TheoryAccess access) : ICommandHandler<CloseGroupTopicCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(CloseGroupTopicCommand command, CancellationToken cancellationToken)
    {
        var groupResult = await access.GroupAsync(command.GroupId, cancellationToken);

        return groupResult.IsFailure ? groupResult : groupResult.Value.CloseTopic(command.TopicId);
    }
}
