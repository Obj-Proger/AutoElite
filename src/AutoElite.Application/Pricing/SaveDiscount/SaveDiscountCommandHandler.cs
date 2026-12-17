using AutoElite.Application.Settings;

namespace AutoElite.Application.Pricing.SaveDiscount;

/// <summary>Creates or updates the discount.</summary>
internal sealed class SaveDiscountCommandHandler(IDiscountRepository repository, SchoolSettingsProvider settingsProvider)
    : ICommandHandler<SaveDiscountCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(SaveDiscountCommand command, CancellationToken cancellationToken)
    {
        Money? amount = null;
        if (command.Kind == DiscountKind.Amount && command.Amount is { } value)
        {
            var settings = await settingsProvider.GetAsync(cancellationToken);
            var amountResult = Money.Create(value, settings.DefaultCurrency);
            if (amountResult.IsFailure)
                return Result.Failure<Guid>(amountResult.Error);

            amount = amountResult.Value;
        }

        if (command.DiscountId is not { } discountId)
        {
            var created = Discount.Create(
                command.Name, command.Description, command.Kind, command.Percent, amount, command.Scope, command.ValidUntil);
            if (created.IsFailure)
                return Result.Failure<Guid>(created.Error);

            repository.Add(created.Value);

            return created.Value.Id;
        }

        var discount = await repository.GetByIdAsync(discountId, cancellationToken);
        if (discount is null)
            return Result.Failure<Guid>(ApplicationErrors.NotFound<Discount>());

        var updated = discount.Update(
            command.Name, command.Description, command.Kind, command.Percent, amount, command.Scope, command.ValidUntil);

        return updated.IsFailure ? Result.Failure<Guid>(updated.Error) : discount.Id;
    }
}
