using AutoElite.Application.Users;

namespace AutoElite.Application.DrivingPractice;

/// <summary>Checks that a user can be the driving instructor of a lesson, a student or a typical week.</summary>
internal sealed class DrivingInstructors(StaffMembers staffMembers, IUserRepository userRepository, ICurrentUser currentUser)
{
    /// <summary>Checks that the user is an active driving instructor of the branch.</summary>
    /// <param name="instructorId">The user.</param>
    /// <param name="branchId">The branch of the contract, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckAsync(Guid instructorId, Guid? branchId, CancellationToken cancellationToken) =>
        await staffMembers.CheckAsync(instructorId, UserRole.DrivingInstructor, branchId, cancellationToken) switch
        {
            StaffCheck.Suitable => Result.Success(),
            StaffCheck.OfAnotherBranch => Result.Failure(ApplicationErrors.DrivingPractice.InstructorOfAnotherBranch),
            _ => Result.Failure(ApplicationErrors.DrivingPractice.NotADrivingInstructor)
        };

    /// <summary>Checks that the user is an active driving instructor inside the caller's branches.</summary>
    /// <param name="instructorId">The user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckInScopeAsync(Guid instructorId, CancellationToken cancellationToken)
    {
        var instructor = await userRepository.GetByIdAsync(instructorId, cancellationToken);
        if (instructor is not null && !DataScope.For(currentUser).Includes(instructor.BranchId))
            return Result.Failure(ApplicationErrors.DrivingPractice.InstructorOfAnotherBranch);

        return await CheckAsync(instructorId, null, cancellationToken);
    }
}
