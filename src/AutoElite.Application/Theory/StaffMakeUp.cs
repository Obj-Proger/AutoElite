using AutoElite.Application.Courses;
using AutoElite.Application.Contracts;
using AutoElite.Application.StudyGroups;

namespace AutoElite.Application.Theory;

/// <summary>Counts a missed topic made up individually with the instructor.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="TopicId">The topic.</param>
/// <param name="CreditedOn">The day the topic was made up.</param>
/// <param name="Comment">A comment, if any.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record CreditTopicCommand(Guid ContractId, Guid TopicId, DateOnly CreditedOn, string? Comment) : ICommand<Guid>;

/// <summary>Handles <see cref="CreditTopicCommand"/>.</summary>
internal sealed class CreditTopicCommandHandler(
    TheoryStudents students, TheoryBooks books, ITopicCreditRepository creditRepository, ICurrentUser currentUser)
    : ICommandHandler<CreditTopicCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreditTopicCommand command, CancellationToken cancellationToken)
    {
        var loaded = await students.ForStaffAsync(command.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<Guid>(loaded.Error);

        var (contract, course) = loaded.Value;
        var book = await books.LoadAsync(course, [contract.Id], cancellationToken);
        if (!book.Rules.IndividualMakeUp)
            return Result.Failure<Guid>(ApplicationErrors.Theory.MakeUpNotAllowed);

        var theory = book.For(contract.Id);
        var state = theory.Topic(command.TopicId)?.State;
        if (state is TopicState.Attended or TopicState.Credited)
            return Result.Failure<Guid>(ApplicationErrors.Theory.TopicAlreadyCounted);

        if (state is not null && state != TopicState.Missed && theory.CurrentGroup?.Format != GroupFormat.SelfStudy)
            return Result.Failure<Guid>(ApplicationErrors.Theory.TopicNotMissed);

        var creditResult = TopicCredit.Individual(
            contract, course, command.TopicId, command.CreditedOn, command.Comment, currentUser.GetRequiredUserId());
        if (creditResult.IsFailure)
            return Result.Failure<Guid>(creditResult.Error);

        creditRepository.Add(creditResult.Value);

        return creditResult.Value.Id;
    }
}

/// <summary>Takes back a topic counted another way than by attendance.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="CreditId">The credit.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record RevokeTopicCreditCommand(Guid ContractId, Guid CreditId) : ICommand;

/// <summary>Handles <see cref="RevokeTopicCreditCommand"/>.</summary>
internal sealed class RevokeTopicCreditCommandHandler(TheoryStudents students, ITopicCreditRepository creditRepository)
    : ICommandHandler<RevokeTopicCreditCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RevokeTopicCreditCommand command, CancellationToken cancellationToken)
    {
        var loaded = await students.ForStaffAsync(command.ContractId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var credit = await creditRepository.GetByIdAsync(command.CreditId, cancellationToken);
        if (credit is null || credit.ContractId != command.ContractId)
            return Result.Failure(ApplicationErrors.NotFound<TopicCredit>());

        creditRepository.Remove(credit);

        return Result.Success();
    }
}

/// <summary>Adds a student of another group of the course to a lesson as a guest.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="ContractId">The guest's contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record AddLessonGuestCommand(Guid LessonId, Guid ContractId) : ICommand;

/// <summary>Handles <see cref="AddLessonGuestCommand"/>.</summary>
internal sealed class AddLessonGuestCommandHandler(
    TheoryAccess access, IContractRepository contractRepository, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<AddLessonGuestCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AddLessonGuestCommand command, CancellationToken cancellationToken)
    {
        var loaded = await access.LessonAsync(command.LessonId, cancellationToken);
        if (loaded.IsFailure)
            return loaded;

        var contract = await contractRepository.GetByIdAsync(command.ContractId, cancellationToken);
        if (contract is null)
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        var (lesson, group) = loaded.Value;

        return lesson.AddGuest(group, contract, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}

/// <summary>A student of another group of the course who may come to a lesson as a guest.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="StudentName">The student's name.</param>
/// <param name="GroupName">The group the student is a member of.</param>
/// <param name="MissedTopics">The topics of the lesson the student missed, in the order of the lesson.</param>
public sealed record GuestCandidateItem(Guid ContractId, string StudentName, string GroupName, IReadOnlyList<string> MissedTopics);

/// <summary>
/// Lists the students of the other groups of the course who may come to a lesson as guests, those who missed its
/// topics first.
/// </summary>
/// <param name="LessonId">The lesson.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record GetLessonGuestCandidatesQuery(Guid LessonId) : IQuery<IReadOnlyList<GuestCandidateItem>>;

/// <summary>Handles <see cref="GetLessonGuestCandidatesQuery"/>.</summary>
internal sealed class GetLessonGuestCandidatesQueryHandler(
    TheoryAccess access,
    ICourseRepository courseRepository,
    IStudyGroupRepository groupRepository,
    IContractRepository contractRepository,
    TheoryBooks books,
    TheoryViews views)
    : IQueryHandler<GetLessonGuestCandidatesQuery, IReadOnlyList<GuestCandidateItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<GuestCandidateItem>>> Handle(
        GetLessonGuestCandidatesQuery query, CancellationToken cancellationToken)
    {
        var loaded = await access.LessonAsync(query.LessonId, cancellationToken);
        if (loaded.IsFailure)
            return Result.Failure<IReadOnlyList<GuestCandidateItem>>(loaded.Error);

        var (lesson, group) = loaded.Value;
        var course = await courseRepository.GetByIdAsync(group.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<IReadOnlyList<GuestCandidateItem>>(ApplicationErrors.NotFound<Course>());

        var members = group.Enrollments.Where(enrollment => enrollment.IsCurrent).Select(enrollment => enrollment.ContractId).ToHashSet();
        var guests = lesson.Guests.Select(guest => guest.ContractId).ToHashSet();
        var others = (await groupRepository.GetActiveOfCourseAsync(group.CourseId, cancellationToken))
            .Where(other => other.Id != group.Id)
            .SelectMany(other => other.Enrollments
                .Where(enrollment => enrollment.IsCurrent && !members.Contains(enrollment.ContractId) && !guests.Contains(enrollment.ContractId))
                .Select(enrollment => (enrollment.ContractId, Group: other)))
            .DistinctBy(item => item.ContractId)
            .ToList();
        if (others.Count == 0)
            return Result.Success<IReadOnlyList<GuestCandidateItem>>([]);

        var contracts = (await contractRepository.GetByIdsAsync([.. others.Select(item => item.ContractId)], cancellationToken))
            .Where(contract => contract.Status == ContractStatus.Active)
            .ToDictionary(contract => contract.Id);
        var book = await books.LoadAsync(course, [.. contracts.Keys], cancellationToken);
        var names = await views.UserNamesAsync(contracts.Values.Select(contract => contract.StudentId), cancellationToken);
        var topicIds = lesson.Parts.Select(part => part.TopicId).Distinct().ToList();
        var titles = course.Topics.ToDictionary(topic => topic.Id, topic => topic.Title);

        IReadOnlyList<GuestCandidateItem> candidates = others
            .Where(item => contracts.ContainsKey(item.ContractId))
            .Select(item =>
            {
                var theory = book.For(item.ContractId);
                var missed = topicIds
                    .Where(topicId => theory.Topic(topicId)?.State == TopicState.Missed)
                    .Select(topicId => titles.GetValueOrDefault(topicId) ?? string.Empty)
                    .ToList();

                return new GuestCandidateItem(
                    item.ContractId,
                    names.GetValueOrDefault(contracts[item.ContractId].StudentId) ?? string.Empty,
                    item.Group.Name,
                    missed);
            })
            .OrderByDescending(candidate => candidate.MissedTopics.Count > 0)
            .ThenBy(candidate => candidate.StudentName, StringComparer.CurrentCulture)
            .ToList();

        return Result.Success(candidates);
    }
}

/// <summary>Removes a guest from a lesson, unless they were marked present.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="ContractId">The guest's contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record RemoveLessonGuestCommand(Guid LessonId, Guid ContractId) : ICommand;

/// <summary>Handles <see cref="RemoveLessonGuestCommand"/>.</summary>
internal sealed class RemoveLessonGuestCommandHandler(TheoryAccess access) : ICommandHandler<RemoveLessonGuestCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RemoveLessonGuestCommand command, CancellationToken cancellationToken)
    {
        var loaded = await access.LessonAsync(command.LessonId, cancellationToken);

        return loaded.IsFailure ? loaded : loaded.Value.Lesson.RemoveGuest(command.ContractId);
    }
}

/// <summary>A topic a transferred student would owe: the new group went through it without them.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Title">Its title.</param>
/// <param name="MissedHours">The hours they would owe.</param>
public sealed record TransferDebtItem(Guid TopicId, string Title, int MissedHours);

/// <summary>What a transfer to another group would leave the student with.</summary>
/// <param name="FromGroupId">The group the student is in now.</param>
/// <param name="ToGroupId">The group to transfer to.</param>
/// <param name="CountedHours">The hours that keep counting for the student.</param>
/// <param name="PlannedHours">The planned hours of the course.</param>
/// <param name="Debt">The topics the student would owe, now and after the transfer.</param>
/// <param name="NewDebt">The topics the student would owe only because of the transfer.</param>
public sealed record TransferPreview(
    Guid FromGroupId, Guid ToGroupId, int CountedHours, int PlannedHours, IReadOnlyList<TransferDebtItem> Debt, IReadOnlyList<TransferDebtItem> NewDebt);

/// <summary>Shows what transferring a student to another group of the course would leave them with.</summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="ToGroupId">The group to transfer to.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.ManageStudyGroups)]
public sealed record PreviewTransferQuery(Guid ContractId, Guid ToGroupId) : IQuery<TransferPreview>;

/// <summary>Handles <see cref="PreviewTransferQuery"/>.</summary>
internal sealed class PreviewTransferQueryHandler(StudentTransfer transfer) : IQueryHandler<PreviewTransferQuery, TransferPreview>
{
    /// <inheritdoc />
    public async Task<Result<TransferPreview>> Handle(PreviewTransferQuery query, CancellationToken cancellationToken)
    {
        var prepared = await transfer.PrepareAsync(query.ContractId, query.ToGroupId, cancellationToken);

        return prepared.IsFailure ? Result.Failure<TransferPreview>(prepared.Error) : prepared.Value.Preview;
    }
}

/// <summary>
/// Transfers a student to another group of the same course: the topics they attended keep counting, and the topics the
/// new group went through without them become a debt.
/// </summary>
/// <param name="ContractId">The student's contract.</param>
/// <param name="ToGroupId">The group to transfer to.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.ManageStudyGroups)]
public sealed record TransferStudentCommand(Guid ContractId, Guid ToGroupId) : ICommand<TransferPreview>;

/// <summary>Handles <see cref="TransferStudentCommand"/>.</summary>
internal sealed class TransferStudentCommandHandler(StudentTransfer transfer, TimeProvider timeProvider)
    : ICommandHandler<TransferStudentCommand, TransferPreview>
{
    /// <inheritdoc />
    public async Task<Result<TransferPreview>> Handle(TransferStudentCommand command, CancellationToken cancellationToken)
    {
        var prepared = await transfer.PrepareAsync(command.ContractId, command.ToGroupId, cancellationToken);
        if (prepared.IsFailure)
            return Result.Failure<TransferPreview>(prepared.Error);

        var (from, to, contract, preview) = prepared.Value;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var withdrawResult = from.Withdraw(contract.Id, utcNow);
        if (withdrawResult.IsFailure)
            return Result.Failure<TransferPreview>(withdrawResult.Error);

        var enrollResult = to.Enroll(contract, utcNow, from.Id);

        return enrollResult.IsFailure ? Result.Failure<TransferPreview>(enrollResult.Error) : preview;
    }
}

/// <summary>A transfer checked and worked out.</summary>
/// <param name="From">The group the student leaves.</param>
/// <param name="To">The group the student joins.</param>
/// <param name="Contract">The student's contract.</param>
/// <param name="Preview">What the transfer leaves the student with.</param>
internal sealed record PreparedTransfer(StudyGroup From, StudyGroup To, Contract Contract, TransferPreview Preview);

/// <summary>Checks and works out a transfer of a student to another group.</summary>
internal sealed class StudentTransfer(
    ContractAccess contractAccess,
    StudyGroupAccess groupAccess,
    ICourseRepository courseRepository,
    TheoryBooks books)
{
    /// <summary>Checks and works out a transfer.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="toGroupId">The group to transfer to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The transfer, or why it cannot be made.</returns>
    public async Task<Result<PreparedTransfer>> PrepareAsync(Guid contractId, Guid toGroupId, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(contractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure<PreparedTransfer>(contractResult.Error);

        var toResult = await groupAccess.LoadAsync(toGroupId, cancellationToken);
        if (toResult.IsFailure)
            return Result.Failure<PreparedTransfer>(toResult.Error);

        var contract = contractResult.Value;
        var to = toResult.Value;
        var course = await courseRepository.GetByIdAsync(contract.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<PreparedTransfer>(ApplicationErrors.NotFound<Course>());

        if (to.CourseId != course.Id)
            return Result.Failure<PreparedTransfer>(DomainErrors.StudyGroup.CourseMismatch);

        var book = await books.LoadAsync(course, [contract.Id], cancellationToken, to);
        var now = book.For(contract.Id);
        if (now.CurrentGroup is not { } from)
            return Result.Failure<PreparedTransfer>(ApplicationErrors.Theory.NoCurrentGroup);

        if (from.Id == to.Id)
            return Result.Failure<PreparedTransfer>(ApplicationErrors.Theory.TransferToSameGroup);

        var after = book.For(contract.Id, to);
        var debtBefore = now.Progress.Debt.Select(topic => topic.TopicId).ToHashSet();
        var debt = after.Progress.Debt.Select(topic => Debt(topic, course)).ToList();

        return new PreparedTransfer(
            from,
            to,
            contract,
            new TransferPreview(
                from.Id,
                to.Id,
                after.Progress.CountedHours,
                after.Progress.PlannedHours,
                debt,
                [.. debt.Where(item => !debtBefore.Contains(item.TopicId))]));
    }

    private static TransferDebtItem Debt(TopicProgress topic, Course course) =>
        new(topic.TopicId, course.Topics.First(item => item.Id == topic.TopicId).Title, topic.MissedHours);
}
