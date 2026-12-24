using AutoElite.Application.StudyGroups;

namespace AutoElite.Application.Exams;

/// <summary>An exam loaded for an action, with its group.</summary>
/// <param name="Exam">The exam.</param>
/// <param name="Group">The group of the exam.</param>
internal sealed record ExamWithGroup(Exam Exam, StudyGroup Group);

/// <summary>
/// Loads an exam for an action of the responsible theory instructor of its group, who schedules the exams of the group;
/// for anyone else the exam is reported as not found.
/// </summary>
internal sealed class ExamAccess(IRepository<Exam> examRepository, IStudyGroupRepository groupRepository, ICurrentUser currentUser)
{
    /// <summary>Loads the exam and its group if the caller is the responsible instructor of the group.</summary>
    /// <param name="examId">The identifier of the exam.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<ExamWithGroup>> LoadForScheduleAsync(Guid examId, CancellationToken cancellationToken)
    {
        var exam = await examRepository.GetByIdAsync(examId, cancellationToken);
        var group = exam is null ? null : await groupRepository.GetByIdAsync(exam.GroupId, cancellationToken);

        return exam is not null && group is not null && group.TheoryInstructorId == currentUser.GetRequiredUserId()
            ? new ExamWithGroup(exam, group)
            : Result.Failure<ExamWithGroup>(ApplicationErrors.NotFound<Exam>());
    }

    /// <summary>Loads the exam and its group for choosing who conducts it.</summary>
    /// <param name="examId">The identifier of the exam.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<ExamWithGroup>> LoadForConductAsync(Guid examId, CancellationToken cancellationToken)
    {
        var exam = await examRepository.GetByIdAsync(examId, cancellationToken);
        var group = exam is null ? null : await groupRepository.GetByIdAsync(exam.GroupId, cancellationToken);

        return exam is not null && group is not null && MayPlanConduct(currentUser, group)
            ? new ExamWithGroup(exam, group)
            : Result.Failure<ExamWithGroup>(ApplicationErrors.NotFound<Exam>());
    }

    /// <summary>Determines whether the caller chooses who conducts the exams of a group.</summary>
    /// <param name="currentUser">The caller.</param>
    /// <param name="group">The group.</param>
    public static bool MayPlanConduct(ICurrentUser currentUser, StudyGroup group) =>
        currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager)
            ? DataScope.For(currentUser).Includes(group.BranchId)
            : group.TheoryInstructorId == currentUser.UserId;

    /// <summary>
    /// Loads the exam and its group for recording or correcting results. The results of a practice exam are recorded by
    /// the driving instructors who see the branch of the group; the results of a theory exam come from the attempts and
    /// are corrected by the responsible instructor of the group.
    /// </summary>
    /// <param name="examId">The identifier of the exam.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<ExamWithGroup>> LoadForResultsAsync(Guid examId, CancellationToken cancellationToken)
    {
        var exam = await examRepository.GetByIdAsync(examId, cancellationToken);
        var group = exam is null ? null : await groupRepository.GetByIdAsync(exam.GroupId, cancellationToken);
        if (exam is null || group is null || !MayRecord(exam, group))
            return Result.Failure<ExamWithGroup>(ApplicationErrors.NotFound<Exam>());

        return new ExamWithGroup(exam, group);
    }

    private bool MayRecord(Exam exam, StudyGroup group) =>
        exam.Kind == ExamKind.Practice
            ? currentUser.IsInRole(UserRole.DrivingInstructor) && DataScope.For(currentUser).Includes(group.BranchId)
            : currentUser.IsInRole(UserRole.TheoryInstructor) && group.TheoryInstructorId == currentUser.UserId;
}
