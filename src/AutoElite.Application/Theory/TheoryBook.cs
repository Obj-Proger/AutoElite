using AutoElite.Application.Settings;
using AutoElite.Application.StudyGroups;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>A lesson as it bears on one student: the lesson, its group and how it counts for them.</summary>
/// <param name="Lesson">The lesson.</param>
/// <param name="Group">Its group.</param>
/// <param name="View">How it counts for the student.</param>
/// <param name="IsGuest">Whether the student comes to it as a guest.</param>
internal sealed record StudentLessonEntry(TheoryLesson Lesson, StudyGroup Group, StudentLesson View, bool IsGuest);

/// <summary>Where one student stands on the theory, with what it was worked out from.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="CurrentGroup">The group the student is a member of, if any.</param>
/// <param name="Lessons">The lessons of the student's groups and those they come to as a guest, in the order of their start.</param>
/// <param name="Credits">The topics counted another way.</param>
/// <param name="Progress">Where the student stands.</param>
internal sealed record StudentTheory(
    Guid ContractId,
    StudyGroup? CurrentGroup,
    IReadOnlyList<StudentLessonEntry> Lessons,
    IReadOnlyList<TopicCredit> Credits,
    TheoryProgress Progress)
{
    /// <summary>Gets where the student stands on a topic.</summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The progress on the topic, or <see langword="null"/> for a topic of another course.</returns>
    public TopicProgress? Topic(Guid topicId) => Progress.Topics.FirstOrDefault(topic => topic.TopicId == topicId);

    /// <summary>Tells whether the student sees the materials of a topic.</summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="rules">The school's rules.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns><see langword="true"/> if the materials are open to the student.</returns>
    public bool IsMaterialOpen(Guid topicId, TheoryRules rules, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var state = Topic(topicId)?.State ?? TopicState.Ahead;
        var lessonStarted = Lessons.Any(entry =>
            entry.Lesson.Status != TheoryLessonStatus.Cancelled
            && entry.Lesson.Time.StartUtc <= utcNow
            && (entry.Group.Id == CurrentGroup?.Id || entry.View.Present == true)
            && entry.Lesson.Parts.Any(part => part.TopicId == topicId));

        return MaterialAccess.IsOpen(
            rules.MaterialVisibility, CurrentGroup?.Format, lessonStarted, CurrentGroup?.IsOpened(topicId) == true, state);
    }
}

/// <summary>
/// The lessons, groups and credits of some students of one course, loaded at once, from which the progress of each is
/// worked out.
/// </summary>
/// <param name="Course">The course.</param>
/// <param name="Groups">The groups the students were ever members of.</param>
/// <param name="Lessons">Every lesson of those groups and those the students come to as guests.</param>
/// <param name="Credits">The credits of the students.</param>
/// <param name="Rules">The school's rules of the theory.</param>
/// <param name="UtcNow">The current UTC time.</param>
internal sealed record TheoryBook(
    Course Course,
    IReadOnlyList<StudyGroup> Groups,
    IReadOnlyList<TheoryLesson> Lessons,
    IReadOnlyList<TopicCredit> Credits,
    TheoryRules Rules,
    DateTime UtcNow)
{
    /// <summary>Gets the topics of the course as planned, in order.</summary>
    public IReadOnlyList<PlannedTopic> Topics { get; } =
        [.. Course.OrderedTopics.Select(topic => new PlannedTopic(topic.Id, topic.AcademicHours))];

    /// <summary>Works out where a student stands.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="transferTo">
    /// A group to work the progress out as if the student had just been transferred to it, or <see langword="null"/>.
    /// </param>
    /// <returns>The student's theory.</returns>
    public StudentTheory For(Guid contractId, StudyGroup? transferTo = null)
    {
        var groups = Groups.Where(group => group.Enrollments.Any(enrollment => enrollment.ContractId == contractId)).ToList();
        var current = transferTo ?? groups.FirstOrDefault(group =>
            group.Enrollments.Any(enrollment => enrollment.ContractId == contractId && enrollment.IsCurrent));
        if (transferTo is not null && !groups.Contains(transferTo))
            groups.Add(transferTo);
        var groupsById = Groups.ToDictionary(group => group.Id);

        var entries = Lessons
            .Where(lesson => groupsById.ContainsKey(lesson.GroupId))
            .Select(lesson => (Lesson: lesson, Group: groupsById[lesson.GroupId]))
            .Where(item => groups.Contains(item.Group) || item.Lesson.Guests.Any(guest => guest.ContractId == contractId))
            .Select(item => Entry(item.Lesson, item.Group, contractId, current))
            .OrderBy(entry => entry.Lesson.Time.StartUtc)
            .ToList();

        var credits = Credits.Where(credit => credit.ContractId == contractId).ToList();
        var progress = TheoryProgressPolicy.Evaluate(
            Topics,
            [.. entries.Select(entry => entry.View)],
            credits.ToDictionary(credit => credit.TopicId, credit => credit.Kind),
            UtcNow);

        return new StudentTheory(contractId, current, entries, credits, progress);
    }

    private static StudentLessonEntry Entry(TheoryLesson lesson, StudyGroup group, Guid contractId, StudyGroup? current)
    {
        var start = lesson.Time.StartUtc;
        var wasMember = group.Enrollments.Any(enrollment =>
            enrollment.ContractId == contractId
            && enrollment.EnrolledAtUtc <= start
            && (enrollment.WithdrawnAtUtc is null || start < enrollment.WithdrawnAtUtc));
        var isGuest = lesson.Guests.Any(guest => guest.ContractId == contractId);
        var mark = lesson.Attendance.FirstOrDefault(attendance => attendance.ContractId == contractId);
        var view = new StudentLesson(
            start, lesson.Status == TheoryLessonStatus.Cancelled, lesson.Parts, wasMember, group.Id == current?.Id, mark?.IsPresent);

        return new StudentLessonEntry(lesson, group, view, isGuest && !wasMember);
    }
}

/// <summary>Loads the theory of students of a course.</summary>
internal sealed class TheoryBooks(
    IStudyGroupRepository groupRepository,
    ITheoryLessonRepository lessonRepository,
    ITopicCreditRepository creditRepository,
    SchoolSettingsProvider settingsProvider,
    TimeProvider timeProvider)
{
    /// <summary>Loads what the progress of some students of a course is worked out from.</summary>
    /// <param name="course">The course of the students.</param>
    /// <param name="contractIds">The students' contracts.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="extraGroup">A group whose lessons are needed too, such as the one a student is to be transferred to.</param>
    /// <returns>The book.</returns>
    public async Task<TheoryBook> LoadAsync(
        Course course, IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken, StudyGroup? extraGroup = null)
    {
        ArgumentNullException.ThrowIfNull(course);

        var groups = (contractIds.Count == 0 ? [] : await groupRepository.GetOfContractsAsync(contractIds, cancellationToken)).ToList();
        if (extraGroup is not null && groups.All(group => group.Id != extraGroup.Id))
            groups.Add(extraGroup);

        var guestLessons = contractIds.Count == 0 ? [] : await lessonRepository.GetWithGuestsAsync(contractIds, cancellationToken);
        var lessons = groups.Count == 0 ? [] : await lessonRepository.GetOfGroupsAsync([.. groups.Select(group => group.Id)], cancellationToken);

        // The groups of the lessons a student came to as a guest are needed too, to tell which group a lesson is of.
        var missing = guestLessons.Select(lesson => lesson.GroupId).Distinct().Where(id => groups.All(group => group.Id != id)).ToList();
        var allGroups = groups.ToList();
        foreach (var groupId in missing)
        {
            if (await groupRepository.GetByIdAsync(groupId, cancellationToken) is { } group)
                allGroups.Add(group);
        }

        var allLessons = lessons.Concat(guestLessons).DistinctBy(lesson => lesson.Id).ToList();
        var credits = contractIds.Count == 0 ? [] : await creditRepository.GetOfContractsAsync(contractIds, cancellationToken);
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return new TheoryBook(course, allGroups, allLessons, credits, settings.TheoryRules, timeProvider.GetUtcNow().UtcDateTime);
    }
}
