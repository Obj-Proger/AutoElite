using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// The discount a contract got, copied from the school's catalog when it was applied, so that later changes to the
/// catalog do not change the contract. The catalog entry is kept by identifier for the reports.
/// </summary>
public sealed class ContractDiscount : ValueObject
{
    /// <summary>Gets the identifier of the discount in the catalog.</summary>
    public Guid DiscountId { get; }

    /// <summary>Gets the name of the discount, as it was when applied.</summary>
    public string Name { get; }

    /// <summary>Gets how the discount reduces the price.</summary>
    public DiscountKind Kind { get; }

    /// <summary>Gets the value: a percentage for <see cref="DiscountKind.Percent"/>, an amount in the contract currency
    /// for <see cref="DiscountKind.Amount"/>.</summary>
    public decimal Value { get; }

    /// <summary>Gets what part of the price the discount reduces.</summary>
    public DiscountScope Scope { get; }

    private ContractDiscount(Guid discountId, string name, DiscountKind kind, decimal value, DiscountScope scope)
    {
        DiscountId = discountId;
        Name = name;
        Kind = kind;
        Value = value;
        Scope = scope;
    }

    /// <summary>Copies a discount of the catalog.</summary>
    /// <param name="discount">The discount.</param>
    /// <returns>The copy.</returns>
    public static ContractDiscount Of(Entities.Discount discount)
    {
        ArgumentNullException.ThrowIfNull(discount);

        return new ContractDiscount(
            discount.Id,
            discount.Name,
            discount.Kind,
            discount.Kind == DiscountKind.Percent ? discount.Percent!.Value : discount.Amount!.Amount,
            discount.Scope);
    }

    /// <summary>Works out how much the discount takes off a base amount, rounded to the minor unit of the currency
    /// and never more than the base.</summary>
    /// <param name="baseAmount">The amount the discount applies to.</param>
    /// <returns>The reduction, in the currency of the base.</returns>
    public Money ReductionOf(Money baseAmount)
    {
        ArgumentNullException.ThrowIfNull(baseAmount);

        var reduction = Kind == DiscountKind.Percent
            ? decimal.Round(baseAmount.Amount * Value / 100m, baseAmount.Currency.MinorUnits, MidpointRounding.AwayFromZero)
            : Value;

        return Money.Create(Math.Min(reduction, baseAmount.Amount), baseAmount.Currency).Value;
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return DiscountId;
        yield return Name;
        yield return Kind;
        yield return Value;
        yield return Scope;
    }
}
