using System.Globalization;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;

namespace AutoElite.Application.DrivingPractice;

/// <summary>Chooses the skills whose grades a student sees; the others stay closed.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="SkillIds">The open skills; empty closes all.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record OpenSkillsCommand(Guid ContractId, IReadOnlyList<Guid> SkillIds) : ICommand;

/// <summary>Handles <see cref="OpenSkillsCommand"/>.</summary>
internal sealed class OpenSkillsCommandHandler(DrivingContractAccess contractAccess, IListItemRepository listRepository)
    : ICommandHandler<OpenSkillsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(OpenSkillsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.SkillIds);

        var accessResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return accessResult;

        var skills = await listRepository.GetListAsync(SchoolList.DrivingSkills, cancellationToken);
        if (command.SkillIds.Any(id => skills.All(skill => skill.Id != id)))
            return Result.Failure(ApplicationErrors.NotFound<ListItem>());

        (await contractAccess.ProfileAsync(accessResult.Value.Contract, cancellationToken)).OpenSkills(command.SkillIds);

        return Result.Success();
    }
}

/// <summary>
/// Gets how the grades of a contract changed over the latest lessons, by skill, with a mark of what is open to the student.
/// The student gets the grades of the open skills alone and only the names of the closed ones.
/// </summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Student, UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetSkillProgressQuery(Guid ContractId) : IQuery<IReadOnlyList<SkillProgressItem>>;

/// <summary>Handles <see cref="GetSkillProgressQuery"/>.</summary>
internal sealed class GetSkillProgressQueryHandler(
    DrivingContractAccess contractAccess, IDrivingSlotQueries slotQueries, IListItemQueries listQueries)
    : IQueryHandler<GetSkillProgressQuery, IReadOnlyList<SkillProgressItem>>
{
    /// <summary>How many of the latest grades of a skill are shown.</summary>
    private const int ShownGrades = 5;

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<SkillProgressItem>>> Handle(
        GetSkillProgressQuery query, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(query.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return Result.Failure<IReadOnlyList<SkillProgressItem>>(accessResult.Error);

        var open = accessResult.Value.Profile?.OpenSkillIds ?? [];
        var lessons = await slotQueries.GetOfContractAsync(query.ContractId, cancellationToken);
        var grades = lessons
            .SelectMany(lesson => lesson.Booking.SkillGrades.Select(grade => (grade.SkillId, lesson.Slot.StartUtc, grade.Grade)))
            .ToLookup(row => row.SkillId);
        var culture = CultureInfo.CurrentUICulture;

        var isStudent = accessResult.Value.Caller == PracticeCaller.Student;

        // A hidden skill is shown only while the caller sees grades of it.
        var skills = (await listQueries.GetItemsAsync(SchoolList.DrivingSkills, cancellationToken))
            .Select(usage => usage.Item)
            .Where(skill => !skill.IsHidden || (grades.Contains(skill.Id) && IsSeen(skill.Id)));

        return Result.Success<IReadOnlyList<SkillProgressItem>>(
        [
            .. skills.Select(skill => new SkillProgressItem(
                skill.Id,
                ListItemName.Of(skill).In(culture),
                open.Contains(skill.Id),
                [
                    .. grades[skill.Id]
                        .Where(row => IsSeen(row.SkillId))
                        .OrderByDescending(row => row.StartUtc)
                        .Take(ShownGrades)
                        .Reverse()
                        .Select(row => new SkillProgressGrade(row.StartUtc, row.Grade))
                ]))
        ]);

        bool IsSeen(Guid skillId) => !isStudent || open.Contains(skillId);
    }
}

/// <summary>Gets the driving lessons of a contract, cancelled ones included, the latest first.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Student, UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetContractDrivingLessonsQuery(Guid ContractId) : IQuery<IReadOnlyList<StudentDrivingLessonItem>>;

/// <summary>Handles <see cref="GetContractDrivingLessonsQuery"/>; the student sees them as in their own schedule.</summary>
internal sealed class GetContractDrivingLessonsQueryHandler(DrivingContractAccess contractAccess, IDrivingSlotQueries slotQueries)
    : IQueryHandler<GetContractDrivingLessonsQuery, IReadOnlyList<StudentDrivingLessonItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<StudentDrivingLessonItem>>> Handle(
        GetContractDrivingLessonsQuery query, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(query.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return Result.Failure<IReadOnlyList<StudentDrivingLessonItem>>(accessResult.Error);

        var lessons = await slotQueries.GetOfContractAsync(query.ContractId, cancellationToken);

        return accessResult.Value.Caller == PracticeCaller.Student
            ? Result.Success<IReadOnlyList<StudentDrivingLessonItem>>(
                [.. lessons.Select(lesson => StudentView.Of(lesson, accessResult.Value.Profile))])
            : Result.Success(lessons);
    }
}
