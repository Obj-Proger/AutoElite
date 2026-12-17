namespace AutoElite.Domain.Enums;

/// <summary>How a discount reduces the price.</summary>
public enum DiscountKind
{
    /// <summary>A share of the price, in percent.</summary>
    Percent = 1,

    /// <summary>A fixed amount of money.</summary>
    Amount = 2
}
