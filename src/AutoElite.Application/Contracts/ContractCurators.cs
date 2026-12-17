using AutoElite.Application.Users;

namespace AutoElite.Application.Contracts;

/// <summary>
/// Settles the curator of a contract: the manager who looks after the student. A manager chosen on purpose must suit the
/// contract; otherwise the curator is the manager responsible for the lead, or the manager who draws up the contract,
/// whichever suits first, and none when an administrator draws it up for nobody's lead.
/// </summary>
internal sealed class ContractCurators(StaffMembers staffMembers, ICurrentUser currentUser)
{
    /// <summary>Checks that the user is an active manager of the whole school or of the contract's branch.</summary>
    /// <param name="curatorId">The identifier of the user.</param>
    /// <param name="branchId">The branch of the contract, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckAsync(Guid curatorId, Guid? branchId, CancellationToken cancellationToken) =>
        await staffMembers.CheckAsync(curatorId, UserRole.Manager, branchId, cancellationToken) switch
        {
            StaffCheck.Suitable => Result.Success(),
            StaffCheck.OfAnotherBranch => Result.Failure(ApplicationErrors.Contract.CuratorOfAnotherBranch),
            _ => Result.Failure(ApplicationErrors.Contract.CuratorNotAManager)
        };

    /// <summary>Settles the curator of a new contract.</summary>
    /// <param name="chosenId">The manager chosen on purpose, if any; it must suit.</param>
    /// <param name="leadManagerId">The manager responsible for the lead the contract comes from, if any.</param>
    /// <param name="branchId">The branch of the contract, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The curator, or <see langword="null"/> for none.</returns>
    public async Task<Result<Guid?>> SettleAsync(
        Guid? chosenId, Guid? leadManagerId, Guid? branchId, CancellationToken cancellationToken)
    {
        if (chosenId is { } chosen)
        {
            var checkResult = await CheckAsync(chosen, branchId, cancellationToken);

            return checkResult.IsFailure ? Result.Failure<Guid?>(checkResult.Error) : chosen;
        }

        Guid? callerId = currentUser.IsInRole(UserRole.Manager) ? currentUser.GetRequiredUserId() : null;
        foreach (var candidate in new[] { leadManagerId, callerId })
        {
            if (candidate is { } id && (await CheckAsync(id, branchId, cancellationToken)).IsSuccess)
                return id;
        }

        return Result.Success<Guid?>(null);
    }
}
