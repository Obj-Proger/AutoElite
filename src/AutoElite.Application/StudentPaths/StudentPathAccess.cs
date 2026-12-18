using AutoElite.Application.Contracts;

namespace AutoElite.Application.StudentPaths;

/// <summary>
/// Loads a contract for the way to the licence: staff see the contracts of their scope, a student only their own; a
/// contract the caller may not see is not found.
/// </summary>
internal sealed class StudentPathAccess(IContractRepository contractRepository, ICurrentUser currentUser)
{
    /// <summary>Loads the contract if the caller may see it.</summary>
    /// <param name="contractId">The identifier of the contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<Contract>> LoadAsync(Guid contractId, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(contractId, cancellationToken);

        return contract is not null && MaySee(contract)
            ? contract
            : Result.Failure<Contract>(ApplicationErrors.NotFound<Contract>());
    }

    /// <summary>Tells whether the caller acts as the student of the contract, not as staff.</summary>
    /// <param name="contract">The contract.</param>
    public bool IsStudentOf(Contract contract) =>
        !IsStaffFor(contract) && contract.StudentId == currentUser.UserId;

    private bool MaySee(Contract contract) => IsStaffFor(contract) || contract.StudentId == currentUser.UserId;

    private bool IsStaffFor(Contract contract) =>
        currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager) && DataScope.For(currentUser).Includes(contract.BranchId);
}
