namespace AutoElite.Application.Contracts.ContractMoney;

/// <summary>Takes an additional service that was not provided off an active contract; the price goes down by it.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="LineId">The line of the service.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record RemoveContractServiceCommand(Guid ContractId, Guid LineId) : ICommand;

/// <summary>Removes the line.</summary>
internal sealed class RemoveContractServiceCommandHandler(ContractAccess contractAccess)
    : ICommandHandler<RemoveContractServiceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RemoveContractServiceCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);

        return contractResult.IsFailure ? contractResult : contractResult.Value.RemoveService(command.LineId);
    }
}

/// <summary>Records whether an additional service on a contract has been provided; allowed in any status.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="LineId">The line of the service.</param>
/// <param name="IsProvided">Whether the school has provided it.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record SetContractServiceProvidedCommand(Guid ContractId, Guid LineId, bool IsProvided) : ICommand;

/// <summary>Marks the line.</summary>
internal sealed class SetContractServiceProvidedCommandHandler(ContractAccess contractAccess)
    : ICommandHandler<SetContractServiceProvidedCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetContractServiceProvidedCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);

        return contractResult.IsFailure
            ? contractResult
            : contractResult.Value.MarkServiceProvided(command.LineId, command.IsProvided);
    }
}
