namespace AutoElite.Application.Users.SetUserWorkZone;

/// <summary>Checks the branches of the zone and sets it.</summary>
internal sealed class SetUserWorkZoneCommandHandler(
    ManagedUsers managedUsers,
    IRepository<Branch> branchRepository,
    ICurrentUser currentUser) : ICommandHandler<SetUserWorkZoneCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetUserWorkZoneCommand command, CancellationToken cancellationToken)
    {
        var managedResult = await managedUsers.LoadAsync(command.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return Result.Failure(managedResult.Error);

        var scope = DataScope.For(currentUser);
        IReadOnlyList<Guid> otherBranchIds = command.WorksInAllBranches ? [] : command.OtherBranchIds;
        foreach (var branchId in otherBranchIds.Prepend(command.BranchId ?? Guid.Empty).Where(id => id != Guid.Empty).Distinct())
        {
            var branchResult = await BranchChecks.CheckAsync(branchRepository, branchId, scope, cancellationToken);
            if (branchResult.IsFailure)
                return branchResult;
        }

        return managedResult.Value.User.SetWorkZone(command.BranchId, command.WorksInAllBranches, otherBranchIds);
    }
}
