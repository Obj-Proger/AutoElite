using AutoElite.Application.Questions;
using AutoElite.Application.StudyGroups;
using AutoElite.Application.TestSessions;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>A question of a self-study test, without its answer.</summary>
/// <param name="QuestionId">The question.</param>
/// <param name="Text">The text.</param>
/// <param name="ImageDocumentId">The document with the image, if any.</param>
/// <param name="Options">The answer options in order.</param>
public sealed record TopicCheckQuestion(Guid QuestionId, string Text, Guid? ImageDocumentId, IReadOnlyList<SessionOptionItem> Options);

/// <summary>A self-study test the student has just started.</summary>
/// <param name="CheckId">The test.</param>
/// <param name="PassPercent">The share of right answers that passes, in percent.</param>
/// <param name="Questions">The questions.</param>
public sealed record TopicCheckDetails(Guid CheckId, int PassPercent, IReadOnlyList<TopicCheckQuestion> Questions);

/// <summary>The result of a self-study test.</summary>
/// <param name="CheckId">The test.</param>
/// <param name="QuestionCount">How many questions it had.</param>
/// <param name="CorrectCount">How many answers were right.</param>
/// <param name="Passed">Whether it was passed, and the topic counted.</param>
public sealed record TopicCheckResult(Guid CheckId, int QuestionCount, int CorrectCount, bool Passed);

/// <summary>Starts a self-study test on a missed topic, or on any topic of a self-study group.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="TopicId">The topic.</param>
[RequireRoles(UserRole.Student)]
public sealed record StartTopicCheckCommand(Guid ContractId, Guid TopicId) : ICommand<TopicCheckDetails>;

/// <summary>Handles <see cref="StartTopicCheckCommand"/>.</summary>
internal sealed class StartTopicCheckCommandHandler(
    TheoryStudents students, TheoryBooks books, TopicMakeUp makeUp, ITopicCheckRepository checkRepository)
    : ICommandHandler<StartTopicCheckCommand, TopicCheckDetails>
{
    /// <inheritdoc />
    public async Task<Result<TopicCheckDetails>> Handle(StartTopicCheckCommand command, CancellationToken cancellationToken)
    {
        var loaded = await students.OwnAsync(command.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<TopicCheckDetails>(loaded.Error);

        var (contract, course) = loaded.Value;
        if (course.Topics.All(topic => topic.Id != command.TopicId))
            return Result.Failure<TopicCheckDetails>(DomainErrors.Course.TopicNotFound);

        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);
        var theory = book.For(contract.Id);
        if (!TopicMakeUp.MaySelfStudy(book, theory, command.TopicId))
            return Result.Failure<TopicCheckDetails>(NotAllowed(book, theory, command.TopicId));

        var questions = await makeUp.DrawAsync(course, contract, command.TopicId, cancellationToken);
        if (questions.Count == 0)
            return Result.Failure<TopicCheckDetails>(ApplicationErrors.Theory.TopicHasNoQuestions);

        var checkResult = TopicCheck.Start(contract, command.TopicId, [.. questions.Select(question => question.Id)], book.UtcNow);
        if (checkResult.IsFailure)
            return Result.Failure<TopicCheckDetails>(checkResult.Error);

        checkRepository.Add(checkResult.Value);

        return new TopicCheckDetails(
            checkResult.Value.Id,
            book.Rules.SelfStudyPassPercent,
            [
                .. questions.Select(question => new TopicCheckQuestion(
                    question.Id,
                    question.Text,
                    question.ImageDocumentId,
                    [.. question.Options.OrderBy(option => option.Position).Select(option => new SessionOptionItem(option.Id, option.Text))]))
            ]);
    }

    /// <summary>Tells why a student may not make up a topic by self-study.</summary>
    /// <param name="book">The book.</param>
    /// <param name="theory">The student's theory.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The error.</returns>
    internal static Error NotAllowed(TheoryBook book, StudentTheory theory, Guid topicId) =>
        !book.Rules.SelfStudyCredit ? ApplicationErrors.Theory.MakeUpNotAllowed
        : theory.Topic(topicId)?.State is TopicState.Attended or TopicState.Credited ? ApplicationErrors.Theory.TopicAlreadyCounted
        : ApplicationErrors.Theory.TopicNotMissed;
}

/// <summary>Submits the answers of a self-study test; a passed test counts the topic.</summary>
/// <param name="CheckId">The test.</param>
/// <param name="Answers">The chosen option of each answered question, at most one per question.</param>
[RequireRoles(UserRole.Student)]
public sealed record SubmitTopicCheckCommand(Guid CheckId, IReadOnlyList<TopicCheckAnswer> Answers) : ICommand<TopicCheckResult>;

/// <summary>An answer to a question of a check.</summary>
/// <param name="QuestionId">The question.</param>
/// <param name="OptionId">The chosen option.</param>
public sealed record TopicCheckAnswer(Guid QuestionId, Guid OptionId);

/// <summary>Handles <see cref="SubmitTopicCheckCommand"/>.</summary>
internal sealed class SubmitTopicCheckCommandHandler(
    ITopicCheckRepository checkRepository,
    IQuestionRepository questionRepository,
    ITopicCreditRepository creditRepository,
    TheoryStudents students,
    TheoryBooks books,
    ICurrentUser currentUser)
    : ICommandHandler<SubmitTopicCheckCommand, TopicCheckResult>
{
    /// <inheritdoc />
    public async Task<Result<TopicCheckResult>> Handle(SubmitTopicCheckCommand command, CancellationToken cancellationToken)
    {
        var check = await checkRepository.GetByIdAsync(command.CheckId, cancellationToken);
        if (check is null || check.StudentId != currentUser.UserId)
            return Result.Failure<TopicCheckResult>(ApplicationErrors.Theory.CheckNotOfStudent);

        var loaded = await students.OwnAsync(check.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<TopicCheckResult>(loaded.Error);

        var (contract, course) = loaded.Value;
        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);
        var questions = await questionRepository.GetByIdsAsync(check.QuestionIds, cancellationToken);
        var submitResult = check.Submit(
            questions,
            (command.Answers ?? []).DistinctBy(answer => answer.QuestionId).ToDictionary(answer => answer.QuestionId, answer => answer.OptionId),
            book.Rules.SelfStudyPassPercent,
            book.UtcNow);
        if (submitResult.IsFailure)
            return Result.Failure<TopicCheckResult>(submitResult.Error);

        var theory = book.For(contract.Id);
        if (submitResult.Value && TopicMakeUp.MaySelfStudy(book, theory, check.TopicId))
        {
            var creditResult = TopicCredit.SelfStudy(contract, course, check.TopicId, check, DateOnly.FromDateTime(book.UtcNow));
            if (creditResult.IsFailure)
                return Result.Failure<TopicCheckResult>(creditResult.Error);

            creditRepository.Add(creditResult.Value);
        }

        return new TopicCheckResult(check.Id, check.QuestionIds.Count, check.CorrectCount ?? 0, submitResult.Value);
    }
}

/// <summary>Counts a topic studied by the student when it has no questions to test.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="TopicId">The topic.</param>
[RequireRoles(UserRole.Student)]
public sealed record MarkTopicStudiedCommand(Guid ContractId, Guid TopicId) : ICommand;

/// <summary>Handles <see cref="MarkTopicStudiedCommand"/>.</summary>
internal sealed class MarkTopicStudiedCommandHandler(
    TheoryStudents students, TheoryBooks books, TopicMakeUp makeUp, ITopicCreditRepository creditRepository)
    : ICommandHandler<MarkTopicStudiedCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(MarkTopicStudiedCommand command, CancellationToken cancellationToken)
    {
        var loaded = await students.OwnAsync(command.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var (contract, course) = loaded.Value;
        if (course.Topics.All(topic => topic.Id != command.TopicId))
            return Result.Failure(DomainErrors.Course.TopicNotFound);

        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);
        var theory = book.For(contract.Id);
        if (!TopicMakeUp.MaySelfStudy(book, theory, command.TopicId))
            return Result.Failure(StartTopicCheckCommandHandler.NotAllowed(book, theory, command.TopicId));

        if ((await makeUp.DrawAsync(course, contract, command.TopicId, cancellationToken)).Count > 0)
            return Result.Failure(ApplicationErrors.Theory.TopicHasQuestions);

        var creditResult = TopicCredit.SelfStudy(contract, course, command.TopicId, null, DateOnly.FromDateTime(book.UtcNow));
        if (creditResult.IsFailure)
            return creditResult;

        creditRepository.Add(creditResult.Value);

        return Result.Success();
    }
}

/// <summary>Signs the calling student up as a guest of another group's lesson to make up a missed topic.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="LessonId">The lesson.</param>
[RequireRoles(UserRole.Student)]
public sealed record JoinLessonAsGuestCommand(Guid ContractId, Guid LessonId) : ICommand;

/// <summary>Handles <see cref="JoinLessonAsGuestCommand"/>.</summary>
internal sealed class JoinLessonAsGuestCommandHandler(
    TheoryStudents students,
    TheoryBooks books,
    ITheoryLessonRepository lessonRepository,
    IStudyGroupRepository groupRepository,
    ICurrentUser currentUser)
    : ICommandHandler<JoinLessonAsGuestCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(JoinLessonAsGuestCommand command, CancellationToken cancellationToken)
    {
        var loaded = await students.OwnAsync(command.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var (contract, course) = loaded.Value;
        var lesson = await lessonRepository.GetByIdAsync(command.LessonId, cancellationToken);
        var group = lesson is null ? null : await groupRepository.GetByIdAsync(lesson.GroupId, cancellationToken);
        if (lesson is null || group is null || group.CourseId != course.Id || !group.IsActive)
            return Result.Failure(ApplicationErrors.NotFound<TheoryLesson>());

        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);
        var theory = book.For(contract.Id);
        if (!book.Rules.GroupMakeUp)
            return Result.Failure(ApplicationErrors.Theory.MakeUpNotAllowed);

        if (group.Id == theory.CurrentGroup?.Id)
            return Result.Failure(ApplicationErrors.Theory.OwnGroupLesson);

        if (lesson.Time.StartUtc <= book.UtcNow)
            return Result.Failure(ApplicationErrors.Theory.LessonStarted);

        if (!lesson.Parts.Any(part => theory.Topic(part.TopicId)?.State == TopicState.Missed))
            return Result.Failure(ApplicationErrors.Theory.TopicNotMissed);

        if (group.Enrollments.Count(enrollment => enrollment.IsCurrent) + lesson.Guests.Count >= group.Capacity)
            return Result.Failure(ApplicationErrors.Theory.LessonFull);

        return lesson.AddGuest(group, contract, currentUser.GetRequiredUserId(), book.UtcNow);
    }
}

/// <summary>Withdraws the calling student from a lesson they signed up to as a guest.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="LessonId">The lesson.</param>
[RequireRoles(UserRole.Student)]
public sealed record LeaveGuestLessonCommand(Guid ContractId, Guid LessonId) : ICommand;

/// <summary>Handles <see cref="LeaveGuestLessonCommand"/>.</summary>
internal sealed class LeaveGuestLessonCommandHandler(
    TheoryStudents students, ITheoryLessonRepository lessonRepository, TimeProvider timeProvider)
    : ICommandHandler<LeaveGuestLessonCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(LeaveGuestLessonCommand command, CancellationToken cancellationToken)
    {
        var loaded = await students.OwnAsync(command.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var lesson = await lessonRepository.GetByIdAsync(command.LessonId, cancellationToken);
        if (lesson is null || lesson.Guests.All(guest => guest.ContractId != command.ContractId))
            return Result.Failure(ApplicationErrors.NotFound<TheoryLesson>());

        if (lesson.Time.StartUtc <= timeProvider.GetUtcNow().UtcDateTime)
            return Result.Failure(ApplicationErrors.Theory.LessonStarted);

        return lesson.RemoveGuest(command.ContractId);
    }
}
