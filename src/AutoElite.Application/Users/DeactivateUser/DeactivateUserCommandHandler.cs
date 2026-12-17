using AutoElite.Application.Contracts;
using AutoElite.Application.Leads;
using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.DeactivateUser;

/// <summary>
/// Hands over the user's students and leads, deactivates the user and revokes all of the user's refresh tokens. The
/// unit of work saves it all at once, or nothing.
/// </summary>
internal sealed class DeactivateUserCommandHandler(
    ManagedUsers managedUsers,
    IUserRoleRepository userRoleRepository,
    IContractRepository contractRepository,
    ILeadRepository leadRepository,
    ContractCurators contractCurators,
    LeadManagers leadManagers,
    IRefreshTokenStore refreshTokenStore,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<DeactivateUserCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeactivateUserCommand command, CancellationToken cancellationToken)
    {
        if (command.UserId == currentUser.GetRequiredUserId())
            return Result.Failure(ApplicationErrors.Account.CannotDeactivateSelf);

        var managedResult = await managedUsers.LoadAsync(command.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return Result.Failure(managedResult.Error);

        var (user, roles) = managedResult.Value;
        if (user.IsActive
            && roles.Contains(UserRole.Administrator)
            && await userRoleRepository.CountActiveAdministratorsAsync(cancellationToken) <= 1)
        {
            return Result.Failure(DomainErrors.UserRoleAssignment.LastAdministrator);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var handOverResult = await HandOverAsync(command, utcNow, cancellationToken);
        if (handOverResult.IsFailure)
            return handOverResult;

        var deactivationResult = user.Deactivate(utcNow);
        if (deactivationResult.IsFailure)
            return deactivationResult;

        await refreshTokenStore.RevokeAllAsync(user.Id, utcNow, cancellationToken);

        return Result.Success();
    }

    private async Task<Result> HandOverAsync(DeactivateUserCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (command.StudentsCuratorId == command.UserId || command.LeadsManagerId == command.UserId)
            return Result.Failure(ApplicationErrors.Account.HandOverToSelf);

        var callerId = currentUser.GetRequiredUserId();
        var contracts = await contractRepository.GetActiveCuratedByAsync(command.UserId, cancellationToken);
        if (contracts.Count > 0 && command.StudentsCuratorId is null)
            return Result.Failure(ApplicationErrors.Account.StudentsNotHandedOver);

        foreach (var contract in contracts)
        {
            var curatorId = command.StudentsCuratorId!.Value;
            var result = await contractCurators.CheckAsync(curatorId, contract.BranchId, cancellationToken);
            if (result.IsSuccess)
                result = contract.AssignCurator(curatorId, callerId, utcNow);

            if (result.IsFailure)
                return result;
        }

        foreach (var lead in await leadRepository.GetOpenOfManagerAsync(command.UserId, cancellationToken))
        {
            var result = command.LeadsManagerId is { } managerId
                ? await leadManagers.CheckAsync(managerId, lead.BranchId, cancellationToken)
                : Result.Success();
            if (result.IsSuccess)
            {
                result = command.LeadsManagerId is { } newManagerId
                    ? lead.AssignManager(newManagerId, callerId, utcNow)
                    : lead.ReturnToPool(callerId, utcNow);
            }

            if (result.IsFailure)
                return result;
        }

        return Result.Success();
    }
}
