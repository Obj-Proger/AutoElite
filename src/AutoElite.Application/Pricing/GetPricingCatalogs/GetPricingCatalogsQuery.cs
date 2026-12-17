namespace AutoElite.Application.Pricing.GetPricingCatalogs;

/// <summary>
/// Reads the discounts, the additional services and the payment schedule templates a contract is priced from. A manager
/// sees what is offered; an administrator can also see what was hidden, to edit the catalogs.
/// </summary>
/// <param name="IncludeHidden">Whether to include what is no longer offered; honoured for an administrator only.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetPricingCatalogsQuery(bool IncludeHidden = false) : IQuery<PricingCatalogs>;
