namespace AutoElite.Application.Contracts.ContractMoney;

/// <summary>Adds an additional service of the catalog to an active contract; the price grows by it.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="ServiceId">The service.</param>
/// <param name="Quantity">How many units, from 1 to 1000.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record AddContractServiceCommand(Guid ContractId, Guid ServiceId, int Quantity) : ICommand<Guid>;

/// <summary>Adds the service and returns the identifier of the new line.</summary>
internal sealed class AddContractServiceCommandHandler(
    ContractAccess contractAccess, ContractPricing contractPricing, TimeProvider timeProvider)
    : ICommandHandler<AddContractServiceCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddContractServiceCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure<Guid>(contractResult.Error);

        var serviceResult = await contractPricing.LoadServiceAsync(command.ServiceId, cancellationToken);
        if (serviceResult.IsFailure)
            return Result.Failure<Guid>(serviceResult.Error);

        var lineResult = contractResult.Value.AddService(serviceResult.Value, command.Quantity, timeProvider.GetUtcNow().UtcDateTime);

        return lineResult.IsFailure ? Result.Failure<Guid>(lineResult.Error) : lineResult.Value.Id;
    }
}
