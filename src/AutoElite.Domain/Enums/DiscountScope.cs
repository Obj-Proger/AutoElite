namespace AutoElite.Domain.Enums;

/// <summary>What part of a contract's price a discount reduces.</summary>
public enum DiscountScope
{
    /// <summary>Only the price of the course.</summary>
    Course = 1,

    /// <summary>The price of the course together with the additional services.</summary>
    Everything = 2
}
