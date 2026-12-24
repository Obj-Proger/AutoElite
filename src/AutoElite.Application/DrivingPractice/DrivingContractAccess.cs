using AutoElite.Application.Contracts;

namespace AutoElite.Application.DrivingPractice;

/// <summary>Who the caller is for a contract.</summary>
internal enum PracticeCaller
{
    /// <summary>The student of the contract.</summary>
    Student = 1,

    /// <summary>A driving instructor who is the own instructor of the student or has given them lessons.</summary>
    Instructor = 2,

    /// <summary>An administrator or a manager of the branch.</summary>
    Office = 3
}

/// <summary>A contract with its practice profile and who the caller is for it.</summary>
/// <param name="Contract">The contract.</param>
/// <param name="Profile">The profile, or <see langword="null"/> if nothing was set yet.</param>
/// <param name="Caller">Who the caller is.</param>
internal sealed record DrivingContract(Contract Contract, PracticeProfile? Profile, PracticeCaller Caller);

/// <summary>
/// Loads a contract for the pages and actions of driving practice. For anyone else than the student, their instructors
/// and the office of the branch the contract is reported as not found.
/// </summary>
internal sealed class DrivingContractAccess(
    IContractRepository contractRepository,
    IPracticeProfileRepository profileRepository,
    IDrivingPracticeReader reader,
    ICurrentUser currentUser)
{
    /// <summary>Loads the contract.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<DrivingContract>> LoadAsync(Guid contractId, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return NotFound();

        var profile = await profileRepository.GetOfContractAsync(contractId, cancellationToken);
        var callerId = currentUser.GetRequiredUserId();
        if (currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager) && DataScope.For(currentUser).Includes(contract.BranchId))
            return new DrivingContract(contract, profile, PracticeCaller.Office);

        if (contract.StudentId == callerId)
            return new DrivingContract(contract, profile, PracticeCaller.Student);

        if (!currentUser.IsInRole(UserRole.DrivingInstructor))
            return NotFound();

        return profile?.InstructorId == callerId || await reader.HasTaughtAsync(contractId, callerId, cancellationToken)
            ? new DrivingContract(contract, profile, PracticeCaller.Instructor)
            : NotFound();
    }

    /// <summary>Gets the profile of the contract, creating it if nothing was set yet.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<PracticeProfile> ProfileAsync(Contract contract, CancellationToken cancellationToken)
    {
        if (await profileRepository.GetOfContractAsync(contract.Id, cancellationToken) is { } profile)
            return profile;

        var created = PracticeProfile.Create(contract);
        profileRepository.Add(created);

        return created;
    }

    private static Result<DrivingContract> NotFound() => Result.Failure<DrivingContract>(ApplicationErrors.NotFound<Contract>());
}
