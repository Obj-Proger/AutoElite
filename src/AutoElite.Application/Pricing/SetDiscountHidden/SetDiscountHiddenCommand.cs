namespace AutoElite.Application.Pricing.SetDiscountHidden;

/// <summary>Stops offering a discount for new contracts, or offers it again; contracts that have it keep it.</summary>
/// <param name="DiscountId">The discount.</param>
/// <param name="IsHidden">Whether to stop offering it.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetDiscountHiddenCommand(Guid DiscountId, bool IsHidden) : ICommand;

/// <summary>Hides or shows the discount.</summary>
internal sealed class SetDiscountHiddenCommandHandler(IDiscountRepository repository) : ICommandHandler<SetDiscountHiddenCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetDiscountHiddenCommand command, CancellationToken cancellationToken)
    {
        var discount = await repository.GetByIdAsync(command.DiscountId, cancellationToken);
        if (discount is null)
            return Result.Failure(ApplicationErrors.NotFound<Discount>());

        if (command.IsHidden)
            discount.Hide();
        else
            discount.Show();

        return Result.Success();
    }
}
