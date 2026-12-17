namespace AutoElite.Application.Contracts.AssignContractCurator;

/// <summary>Loads the contract in the caller's scope, checks the manager and makes the manager its curator.</summary>
internal sealed class AssignContractCuratorCommandHandler(
    ContractAccess contractAccess,
    ContractCurators contractCurators,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<AssignContractCuratorCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AssignContractCuratorCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure(contractResult.Error);

        var contract = contractResult.Value;
        var checkResult = await contractCurators.CheckAsync(command.CuratorId, contract.BranchId, cancellationToken);
        if (checkResult.IsFailure)
            return checkResult;

        return contract.AssignCurator(command.CuratorId, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}
