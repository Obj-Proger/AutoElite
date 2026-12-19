using AutoElite.Application.StudyGroups;
using AutoElite.Application.TestSessions;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>Gets where the calling student stands on the theory of a contract.</summary>
/// <param name="ContractId">The student's contract.</param>
[RequireRoles(UserRole.Student)]
public sealed record GetMyTheoryQuery(Guid ContractId) : IQuery<StudentTheoryDetails>;

/// <summary>Handles <see cref="GetMyTheoryQuery"/>.</summary>
internal sealed class GetMyTheoryQueryHandler(TheoryStudents students, TheoryBooks books, TheoryViews views)
    : IQueryHandler<GetMyTheoryQuery, StudentTheoryDetails>
{
    /// <inheritdoc />
    public async Task<Result<StudentTheoryDetails>> Handle(GetMyTheoryQuery query, CancellationToken cancellationToken)
    {
        var loaded = await students.OwnAsync(query.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<StudentTheoryDetails>(loaded.Error);

        var (contract, course) = loaded.Value;
        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);

        return await views.StudentAsync(book, book.For(contract.Id), cancellationToken);
    }
}

/// <summary>Gets where a student stands on the theory, for the student card and the instructor.</summary>
/// <param name="ContractId">The student's contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record GetContractTheoryQuery(Guid ContractId) : IQuery<StudentTheoryDetails>;

/// <summary>Handles <see cref="GetContractTheoryQuery"/>.</summary>
internal sealed class GetContractTheoryQueryHandler(TheoryStudents students, TheoryBooks books, TheoryViews views)
    : IQueryHandler<GetContractTheoryQuery, StudentTheoryDetails>
{
    /// <inheritdoc />
    public async Task<Result<StudentTheoryDetails>> Handle(GetContractTheoryQuery query, CancellationToken cancellationToken)
    {
        var loaded = await students.ForStaffAsync(query.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<StudentTheoryDetails>(loaded.Error);

        var (contract, course) = loaded.Value;
        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);

        return await views.StudentAsync(book, book.For(contract.Id), cancellationToken);
    }
}

/// <summary>Gets a topic of the calling student's programme with its materials and the ways to make it up.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="TopicId">The topic.</param>
[RequireRoles(UserRole.Student)]
public sealed record GetMyTheoryTopicQuery(Guid ContractId, Guid TopicId) : IQuery<StudentTopicDetails>;

/// <summary>Handles <see cref="GetMyTheoryTopicQuery"/>.</summary>
internal sealed class GetMyTheoryTopicQueryHandler(
    TheoryStudents students,
    TheoryBooks books,
    TheoryViews views,
    ITopicMaterialRepository materialRepository,
    TopicMakeUp makeUp)
    : IQueryHandler<GetMyTheoryTopicQuery, StudentTopicDetails>
{
    /// <inheritdoc />
    public async Task<Result<StudentTopicDetails>> Handle(GetMyTheoryTopicQuery query, CancellationToken cancellationToken)
    {
        var loaded = await students.OwnAsync(query.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<StudentTopicDetails>(loaded.Error);

        var (contract, course) = loaded.Value;
        var topic = course.Topics.FirstOrDefault(item => item.Id == query.TopicId);
        if (topic is null)
            return Result.Failure<StudentTopicDetails>(DomainErrors.Course.TopicNotFound);

        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);
        var theory = book.For(contract.Id);
        var materials = await materialRepository.GetOfTopicAsync(topic.Id, cancellationToken);
        var item = TheoryViews.Topics(book, theory, new Dictionary<Guid, int> { [topic.Id] = materials.Count })
            .Single(found => found.TopicId == topic.Id);
        var classroomNames = await views.ClassroomNamesAsync(cancellationToken);
        var lessons = theory.Lessons
            .Where(entry => entry.Lesson.Parts.Any(part => part.TopicId == topic.Id)
                && (entry.View.IsCurrentGroup || entry.View.WasMember || entry.IsGuest))
            .Select(entry => TheoryViews.Lesson(
                entry.Lesson, entry.Group, course, classroomNames, book.Rules, book.UtcNow, entry.IsGuest, entry.View.Present))
            .ToList();
        var options = await makeUp.OptionsAsync(book, theory, contract, topic.Id, cancellationToken);

        return new StudentTopicDetails(
            contract.Id,
            item,
            topic.Description,
            item.MaterialsOpen ? await views.MaterialsAsync(materials, cancellationToken) : [],
            lessons,
            TheoryViews.Ways(book.Rules),
            options.CanSelfStudy,
            options.QuestionCount,
            options.LastCheck,
            options.GuestLessons);
    }
}

/// <summary>What a student can do to make up a topic.</summary>
/// <param name="CanSelfStudy">Whether the student may make it up by self-study now.</param>
/// <param name="QuestionCount">How many questions its test draws from, up to the size of a test.</param>
/// <param name="LastCheck">The student's latest test on it.</param>
/// <param name="CanJoinGroup">Whether the student may come to a lesson of another group.</param>
/// <param name="GuestLessons">The lessons of other groups the student may come to.</param>
internal sealed record TopicMakeUpOptions(
    bool CanSelfStudy, int QuestionCount, TopicCheckSummary? LastCheck, bool CanJoinGroup, IReadOnlyList<GuestLessonOption> GuestLessons);

/// <summary>Works out the ways a student can make up a topic.</summary>
internal sealed class TopicMakeUp(
    IQuestionPicker questionPicker,
    ITopicCheckRepository checkRepository,
    IStudyGroupRepository groupRepository,
    ITheoryLessonRepository lessonRepository,
    TheoryViews views)
{
    /// <summary>The most questions a self-study test has.</summary>
    public const int TestSize = 10;

    /// <summary>Tells whether a student may make up a topic by self-study now.</summary>
    /// <param name="book">The book.</param>
    /// <param name="theory">The student's theory.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns><see langword="true"/> if the school allows it and the topic is missed, or the group studies by itself.</returns>
    public static bool MaySelfStudy(TheoryBook book, StudentTheory theory, Guid topicId)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(theory);

        var state = theory.Topic(topicId)?.State;
        if (!book.Rules.SelfStudyCredit || state is null or TopicState.Attended or TopicState.Credited)
            return false;

        return state == TopicState.Missed || theory.CurrentGroup?.Format == GroupFormat.SelfStudy;
    }

    /// <summary>Draws the questions of a self-study test on a topic.</summary>
    /// <param name="course">The course.</param>
    /// <param name="contract">The student's contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The questions, at most <see cref="TestSize"/>.</returns>
    public Task<IReadOnlyList<Question>> DrawAsync(Course course, Contract contract, Guid topicId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(contract);

        var topic = course.Topics.Single(item => item.Id == topicId);

        return questionPicker.PickAsync(
            new QuestionPick(contract.Category, null, topic.QuestionTopicIds, TestSize, []), cancellationToken);
    }

    /// <summary>Works out the ways a student can make up a topic.</summary>
    /// <param name="book">The book.</param>
    /// <param name="theory">The student's theory.</param>
    /// <param name="contract">The student's contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The options.</returns>
    public async Task<TopicMakeUpOptions> OptionsAsync(
        TheoryBook book, StudentTheory theory, Contract contract, Guid topicId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(theory);
        ArgumentNullException.ThrowIfNull(contract);

        var canSelfStudy = MaySelfStudy(book, theory, topicId);
        var questions = canSelfStudy ? (await DrawAsync(book.Course, contract, topicId, cancellationToken)).Count : 0;
        var check = await checkRepository.GetLatestAsync(contract.Id, topicId, cancellationToken);
        var summary = check is null
            ? null
            : new TopicCheckSummary(check.Id, check.QuestionIds.Count, check.SubmittedAtUtc, check.CorrectCount, check.Passed);

        var canJoin = book.Rules.GroupMakeUp && theory.Topic(topicId)?.State == TopicState.Missed;
        var guestLessons = canJoin
            ? await GuestLessonsAsync(book, theory, contract.Id, topicId, cancellationToken)
            : [];

        return new TopicMakeUpOptions(canSelfStudy, questions, summary, canJoin, guestLessons);
    }

    private async Task<IReadOnlyList<GuestLessonOption>> GuestLessonsAsync(
        TheoryBook book, StudentTheory theory, Guid contractId, Guid topicId, CancellationToken cancellationToken)
    {
        var groups = (await groupRepository.GetActiveOfCourseAsync(book.Course.Id, cancellationToken))
            .Where(group => group.Id != theory.CurrentGroup?.Id)
            .ToDictionary(group => group.Id);
        if (groups.Count == 0)
            return [];

        var lessons = await lessonRepository.GetUpcomingOfGroupsAsync([.. groups.Keys], book.UtcNow, cancellationToken);
        var classroomNames = await views.ClassroomNamesAsync(cancellationToken);

        return
        [
            .. lessons
                .Where(lesson => lesson.Status == TheoryLessonStatus.Scheduled && lesson.Parts.Any(part => part.TopicId == topicId))
                .Select(lesson =>
                {
                    var group = groups[lesson.GroupId];
                    var members = group.Enrollments.Count(enrollment => enrollment.IsCurrent);
                    var registered = lesson.Guests.Any(guest => guest.ContractId == contractId);

                    return new GuestLessonOption(
                        TheoryViews.Lesson(lesson, group, book.Course, classroomNames, book.Rules, book.UtcNow, registered),
                        Math.Max(0, group.Capacity - members - lesson.Guests.Count),
                        registered);
                })
                .Where(option => option.Registered || option.FreeSeats > 0)
        ];
    }
}
