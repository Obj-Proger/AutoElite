using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A named discount of the school's catalog, such as «Family» or «Winter offer»: a percentage or an amount taken off
/// the course price or off the whole contract, which a manager applies to a contract.
/// </summary>
/// <remarks>
/// A contract copies the discount when it is applied (<see cref="ContractDiscount"/>), so editing the catalog changes
/// only later contracts. A discount that contracts use can only be hidden, which the application checks; a hidden or
/// expired discount is not offered for new contracts.
/// </remarks>
public sealed class Discount : AuditableEntity
{
    /// <summary>The longest name.</summary>
    public const int MaxNameLength = 100;

    /// <summary>The longest description.</summary>
    public const int MaxDescriptionLength = 300;

    /// <summary>Gets the name.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets who or what the discount is for, if told, such as «Second member of a family».</summary>
    public string? Description { get; private set; }

    /// <summary>Gets how the discount reduces the price.</summary>
    public DiscountKind Kind { get; private set; }

    /// <summary>Gets the percentage, greater than 0 and below 100, for <see cref="DiscountKind.Percent"/>.</summary>
    public decimal? Percent { get; private set; }

    /// <summary>Gets the amount for <see cref="DiscountKind.Amount"/>; it applies only to contracts in its currency.</summary>
    public Money? Amount { get; private set; }

    /// <summary>Gets what part of a contract's price the discount reduces.</summary>
    public DiscountScope Scope { get; private set; }

    /// <summary>Gets the last day the discount is offered for new contracts, or <see langword="null"/> for no limit.</summary>
    public DateOnly? ValidUntil { get; private set; }

    /// <summary>Gets a value indicating whether the discount is no longer offered for new contracts.</summary>
    public bool IsHidden { get; private set; }

    private Discount(Guid id) : base(id)
    {
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private Discount()
    {
    }

    /// <summary>Adds a discount to the catalog.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="description">Who or what the discount is for, if told.</param>
    /// <param name="kind">How the discount reduces the price.</param>
    /// <param name="percent">The percentage for a percent discount, greater than 0 and below 100, two decimals at most.</param>
    /// <param name="amount">The amount for an amount discount, greater than zero.</param>
    /// <param name="scope">What part of the price the discount reduces.</param>
    /// <param name="validUntil">The last day the discount is offered, if limited.</param>
    /// <returns>The discount, or the first validation failure encountered.</returns>
    public static Result<Discount> Create(
        string? name, string? description, DiscountKind kind, decimal? percent, Money? amount, DiscountScope scope, DateOnly? validUntil)
    {
        var discount = new Discount(Guid.CreateVersion7());
        var result = discount.Update(name, description, kind, percent, amount, scope, validUntil);

        return result.IsFailure ? Result.Failure<Discount>(result.Error) : discount;
    }

    /// <summary>Changes the discount; contracts that already have it keep the copy they got.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="description">Who or what the discount is for, if told.</param>
    /// <param name="kind">How the discount reduces the price.</param>
    /// <param name="percent">The percentage for a percent discount, greater than 0 and below 100, two decimals at most.</param>
    /// <param name="amount">The amount for an amount discount, greater than zero.</param>
    /// <param name="scope">What part of the price the discount reduces.</param>
    /// <param name="validUntil">The last day the discount is offered, if limited.</param>
    /// <returns>Success, or the first validation failure encountered.</returns>
    public Result Update(
        string? name, string? description, DiscountKind kind, decimal? percent, Money? amount, DiscountScope scope, DateOnly? validUntil)
    {
        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.Discount.NameEmpty, DomainErrors.Discount.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        var descriptionResult = Guard.OptionalText(description, MaxDescriptionLength, DomainErrors.Discount.DescriptionTooLong);
        if (descriptionResult.IsFailure)
            return Result.Failure(descriptionResult.Error);

        var kindResult = Guard.DefinedEnum(kind, DomainErrors.Discount.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure(kindResult.Error);

        var scopeResult = Guard.DefinedEnum(scope, DomainErrors.Discount.ScopeNotDefined);
        if (scopeResult.IsFailure)
            return Result.Failure(scopeResult.Error);

        if (kind == DiscountKind.Percent
            && (percent is not { } share || share <= 0m || share >= 100m || decimal.Round(share, 2) != share))
            return Result.Failure(DomainErrors.Discount.PercentOutOfRange);

        if (kind == DiscountKind.Amount && amount is not { IsPositive: true })
            return Result.Failure(DomainErrors.Discount.AmountNotPositive);

        Name = nameResult.Value;
        Description = descriptionResult.Value;
        Kind = kind;
        Percent = kind == DiscountKind.Percent ? percent : null;
        Amount = kind == DiscountKind.Amount ? amount : null;
        Scope = scope;
        ValidUntil = validUntil;

        return Result.Success();
    }

    /// <summary>Stops offering the discount for new contracts; the contracts that have it keep it.</summary>
    public void Hide() => IsHidden = true;

    /// <summary>Offers the discount for new contracts again.</summary>
    public void Show() => IsHidden = false;

    /// <summary>Checks that the discount can be applied to a contract on a day.</summary>
    /// <param name="currency">The currency of the contract.</param>
    /// <param name="today">The current day of the school.</param>
    /// <returns>Success, or a failure if the discount is hidden, expired, or an amount in another currency.</returns>
    public Result CanBeAppliedTo(Currency currency, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(currency);

        if (IsHidden)
            return Result.Failure(DomainErrors.Discount.Hidden);

        if (ValidUntil is { } last && today > last)
            return Result.Failure(DomainErrors.Discount.Expired);

        return Amount is { } amount && amount.Currency != currency
            ? Result.Failure(DomainErrors.Discount.CurrencyMismatch)
            : Result.Success();
    }
}
