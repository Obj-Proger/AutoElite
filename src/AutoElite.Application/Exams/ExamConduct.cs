using AutoElite.Application.Common.Validation;
using AutoElite.Application.Settings;
using AutoElite.Application.StudyGroups;
using FluentValidation;

namespace AutoElite.Application.Exams;

/// <summary>
/// Chooses who conducts an exam and how long it lasts, also after it took place, as the hours of the examiner depend on
/// both. The responsible theory instructor of the group does it, as do managers of the branch and administrators.
/// </summary>
/// <param name="ExamId">The exam.</param>
/// <param name="ExaminerId">The instructor, or <see langword="null"/> for nobody yet.</param>
/// <param name="DurationMinutes">How long the exam lasts, in minutes.</param>
[RequireRoles(UserRole.TheoryInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record AssignExaminerCommand(Guid ExamId, Guid? ExaminerId, int DurationMinutes) : ICommand;

/// <summary>Checks the rights of the caller and the role of the instructor.</summary>
internal sealed class AssignExaminerCommandHandler(
    ExamAccess examAccess, Examiners examiners, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<AssignExaminerCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AssignExaminerCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await examAccess.LoadForConductAsync(command.ExamId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var (exam, group) = loadResult.Value;
        if (command.ExaminerId is { } examinerId && examinerId != exam.ExaminerId)
        {
            var examinerResult = await examiners.CheckAsync(examinerId, exam.Kind, group.BranchId, cancellationToken);
            if (examinerResult.IsFailure)
                return examinerResult;
        }

        return exam.AssignExaminer(
            command.ExaminerId, command.DurationMinutes, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}

/// <summary>Lists the instructors who can conduct an exam of a group, and how long such an exam lasts by the settings.</summary>
/// <param name="GroupId">The study group.</param>
/// <param name="Kind">Theory or practice.</param>
[RequireRoles(UserRole.TheoryInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetExaminersQuery(Guid GroupId, ExamKind Kind) : IQuery<ExaminerChoice>;

/// <summary>Who can conduct an exam and how long it lasts by the settings.</summary>
/// <param name="Instructors">The instructors, by name.</param>
/// <param name="DurationMinutes">The duration by the settings of the school, in minutes.</param>
public sealed record ExaminerChoice(IReadOnlyList<ExaminerItem> Instructors, int DurationMinutes);

/// <summary>Checks the kind.</summary>
internal sealed class GetExaminersQueryValidator : AbstractValidator<GetExaminersQuery>
{
    public GetExaminersQueryValidator()
    {
        RuleFor(query => query.Kind).IsInEnum().WithError(DomainErrors.Exam.KindNotDefined);
    }
}

/// <summary>Reads the instructors who work with the branch of the group.</summary>
internal sealed class GetExaminersQueryHandler(
    IExamQueries queries, IStudyGroupRepository groupRepository, SchoolSettingsProvider settingsProvider, ICurrentUser currentUser)
    : IQueryHandler<GetExaminersQuery, ExaminerChoice>
{
    /// <inheritdoc />
    public async Task<Result<ExaminerChoice>> Handle(GetExaminersQuery query, CancellationToken cancellationToken)
    {
        var group = await groupRepository.GetByIdAsync(query.GroupId, cancellationToken);
        if (group is null || !ExamAccess.MayPlanConduct(currentUser, group))
            return Result.Failure<ExaminerChoice>(ApplicationErrors.NotFound<StudyGroup>());

        var settings = await settingsProvider.GetAsync(cancellationToken);

        return new ExaminerChoice(
            await queries.GetExaminersAsync(Examiners.RoleOf(query.Kind), group.BranchId, cancellationToken),
            settings.MinutesOf(query.Kind));
    }
}
