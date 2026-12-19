using AutoElite.Application.Courses;
using AutoElite.Application.Contracts;
using AutoElite.Application.StudyGroups;

namespace AutoElite.Application.Theory;

/// <summary>Loads the contract whose theory a request is about, if the caller may see it.</summary>
internal sealed class TheoryStudents(
    IContractRepository contractRepository,
    IStudyGroupRepository groupRepository,
    ICourseRepository courseRepository,
    ICurrentUser currentUser)
{
    /// <summary>Loads a contract of the calling student, with its course.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The contract and its course, or not found.</returns>
    public async Task<Result<(Contract Contract, Course Course)>> OwnAsync(Guid contractId, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null || contract.StudentId != currentUser.UserId)
            return Result.Failure<(Contract, Course)>(ApplicationErrors.NotFound<Contract>());

        return await WithCourseAsync(contract, cancellationToken);
    }

    /// <summary>
    /// Loads a contract the calling staff member may see the theory of: the office within its zone, and a theory
    /// instructor of a group the student is or was a member of.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The contract and its course, or not found.</returns>
    public async Task<Result<(Contract Contract, Course Course)>> ForStaffAsync(Guid contractId, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return Result.Failure<(Contract, Course)>(ApplicationErrors.NotFound<Contract>());

        var office = (currentUser.IsInRole(UserRole.Administrator) || currentUser.IsInRole(UserRole.Manager))
            && DataScope.For(currentUser).Includes(contract.BranchId);
        if (!office)
        {
            var groups = currentUser.IsInRole(UserRole.TheoryInstructor)
                ? await groupRepository.GetOfContractsAsync([contract.Id], cancellationToken)
                : [];
            if (!groups.Any(group => group.TheoryInstructorId == currentUser.UserId))
                return Result.Failure<(Contract, Course)>(ApplicationErrors.NotFound<Contract>());
        }

        return await WithCourseAsync(contract, cancellationToken);
    }

    private async Task<Result<(Contract Contract, Course Course)>> WithCourseAsync(Contract contract, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByIdAsync(contract.CourseId, cancellationToken);

        return course is null
            ? Result.Failure<(Contract, Course)>(ApplicationErrors.NotFound<Course>())
            : (contract, course);
    }
}
