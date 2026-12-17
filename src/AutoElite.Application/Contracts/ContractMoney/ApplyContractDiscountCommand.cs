namespace AutoElite.Application.Contracts.ContractMoney;

/// <summary>
/// Gives an active contract a discount of the catalog, replacing the one it had, or takes the discount off. The price
/// changes and the payment schedule follows it in its last parts.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="DiscountId">The discount; empty to take it off.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.ChangeContractPrice)]
public sealed record ApplyContractDiscountCommand(Guid ContractId, Guid? DiscountId) : ICommand;

/// <summary>Checks that the discount can be given today and applies it.</summary>
internal sealed class ApplyContractDiscountCommandHandler(
    ContractAccess contractAccess, ContractPricing contractPricing, LocalTimes localTimes, TimeProvider timeProvider)
    : ICommandHandler<ApplyContractDiscountCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ApplyContractDiscountCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return contractResult;

        var contract = contractResult.Value;
        if (command.DiscountId is not { } discountId)
            return contract.ApplyDiscount(null);

        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, contract.BranchId, cancellationToken);
        var discountResult = await contractPricing.LoadDiscountAsync(discountId, contract.Price.Currency, today, cancellationToken);

        return discountResult.IsFailure ? discountResult : contract.ApplyDiscount(discountResult.Value);
    }
}
