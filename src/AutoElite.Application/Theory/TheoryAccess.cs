using AutoElite.Application.StudyGroups;
using AutoElite.Application.TheoryLessons;

namespace AutoElite.Application.Theory;

/// <summary>
/// Decides who may run the theory of a group: the administrator, a manager allowed to manage groups whose zone holds the
/// group's branch, and the group's theory instructor (or, for a lesson, the instructor who teaches it).
/// </summary>
internal sealed class TheoryAccess(
    IStudyGroupRepository groupRepository,
    ITheoryLessonRepository lessonRepository,
    ICurrentUser currentUser,
    IPermissions permissions)
{
    /// <summary>Loads a group the caller may run.</summary>
    /// <param name="groupId">The group.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The group, or not found when the caller may not run it.</returns>
    public async Task<Result<StudyGroup>> GroupAsync(Guid groupId, CancellationToken cancellationToken)
    {
        var group = await groupRepository.GetByIdAsync(groupId, cancellationToken);

        return group is not null && await MayRunAsync(group, null, cancellationToken)
            ? group
            : Result.Failure<StudyGroup>(ApplicationErrors.NotFound<StudyGroup>());
    }

    /// <summary>Loads a lesson the caller may run, with its group.</summary>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lesson and its group, or not found when the caller may not run it.</returns>
    public async Task<Result<LessonWithGroup>> LessonAsync(Guid lessonId, CancellationToken cancellationToken)
    {
        var lesson = await lessonRepository.GetByIdAsync(lessonId, cancellationToken);
        var group = lesson is null ? null : await groupRepository.GetByIdAsync(lesson.GroupId, cancellationToken);

        return lesson is not null && group is not null && await MayRunAsync(group, lesson, cancellationToken)
            ? new LessonWithGroup(lesson, group)
            : Result.Failure<LessonWithGroup>(ApplicationErrors.NotFound<TheoryLesson>());
    }

    /// <summary>Tells whether the caller manages the groups of a branch as the office.</summary>
    /// <param name="branchId">The branch, or <see langword="null"/> for a group of no branch.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> for the administrator and an allowed manager of the branch.</returns>
    public async Task<bool> IsOfficeAsync(Guid? branchId, CancellationToken cancellationToken)
    {
        if (currentUser.IsInRole(UserRole.Administrator))
            return true;

        return currentUser.IsInRole(UserRole.Manager)
            && DataScope.For(currentUser).Includes(branchId)
            && await permissions.AllowsAsync(Permission.ManageStudyGroups, [UserRole.Manager], cancellationToken);
    }

    private async Task<bool> MayRunAsync(StudyGroup group, TheoryLesson? lesson, CancellationToken cancellationToken)
    {
        var callerId = currentUser.UserId;
        if (currentUser.IsInRole(UserRole.TheoryInstructor)
            && (group.TheoryInstructorId == callerId || lesson?.InstructorId == callerId))
            return true;

        return await IsOfficeAsync(group.BranchId, cancellationToken);
    }
}
