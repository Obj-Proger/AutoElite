namespace AutoElite.Application.Pricing.SaveDiscount;

/// <summary>
/// Adds a discount to the catalog or changes one; contracts that already have the discount keep the copy they got. An
/// amount is in the school's default currency.
/// </summary>
/// <param name="DiscountId">The discount to change; empty to add one.</param>
/// <param name="Name">The name. Required.</param>
/// <param name="Description">Who or what the discount is for, if told.</param>
/// <param name="Kind">How the discount reduces the price.</param>
/// <param name="Percent">The percentage, for a percent discount.</param>
/// <param name="Amount">The amount, for an amount discount.</param>
/// <param name="Scope">What the discount reduces.</param>
/// <param name="ValidUntil">The last day it is offered, if limited.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SaveDiscountCommand(
    Guid? DiscountId,
    string? Name,
    string? Description,
    DiscountKind Kind,
    decimal? Percent,
    decimal? Amount,
    DiscountScope Scope,
    DateOnly? ValidUntil) : ICommand<Guid>;
