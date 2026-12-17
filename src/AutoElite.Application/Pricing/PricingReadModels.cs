namespace AutoElite.Application.Pricing;

/// <summary>A discount of the catalog.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">Who or what the discount is for, if told.</param>
/// <param name="Kind">How the discount reduces the price.</param>
/// <param name="Percent">The percentage of a percent discount.</param>
/// <param name="Amount">The amount of an amount discount.</param>
/// <param name="Currency">The currency of an amount discount.</param>
/// <param name="Scope">What the discount reduces.</param>
/// <param name="ValidUntil">The last day it is offered, if limited.</param>
/// <param name="IsHidden">Whether it is no longer offered.</param>
public sealed record DiscountDetails(
    Guid Id,
    string Name,
    string? Description,
    DiscountKind Kind,
    decimal? Percent,
    decimal? Amount,
    string? Currency,
    DiscountScope Scope,
    DateOnly? ValidUntil,
    bool IsHidden)
{
    /// <summary>Creates the details of a discount.</summary>
    /// <param name="discount">The discount.</param>
    /// <returns>The details.</returns>
    public static DiscountDetails From(Discount discount)
    {
        ArgumentNullException.ThrowIfNull(discount);

        return new DiscountDetails(
            discount.Id, discount.Name, discount.Description, discount.Kind, discount.Percent, discount.Amount?.Amount,
            discount.Amount?.Currency.Code, discount.Scope, discount.ValidUntil, discount.IsHidden);
    }
}

/// <summary>An additional service of the catalog.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">What the service is, if told.</param>
/// <param name="Unit">What its price is for.</param>
/// <param name="Price">The price of one unit.</param>
/// <param name="Currency">The currency of the price.</param>
/// <param name="IsHidden">Whether it is no longer offered.</param>
public sealed record AdditionalServiceDetails(
    Guid Id, string Name, string? Description, ServiceUnit Unit, decimal Price, string Currency, bool IsHidden)
{
    /// <summary>Creates the details of a service.</summary>
    /// <param name="service">The service.</param>
    /// <returns>The details.</returns>
    public static AdditionalServiceDetails From(AdditionalService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        return new AdditionalServiceDetails(
            service.Id, service.Name, service.Description, service.Unit, service.Price.Amount, service.Price.Currency.Code,
            service.IsHidden);
    }
}

/// <summary>A part of a payment schedule template.</summary>
/// <param name="SharePercent">The share of the price, in percent.</param>
/// <param name="OffsetMonths">The months after the start of training the part is due.</param>
/// <param name="OffsetDays">The days after that the part is due.</param>
public sealed record SchedulePartDetails(decimal SharePercent, int OffsetMonths, int OffsetDays);

/// <summary>A payment schedule template.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name, translated for a built-in template that was not renamed.</param>
/// <param name="IsBuiltIn">Whether the template came with the system.</param>
/// <param name="Kind">How the template spreads the price.</param>
/// <param name="Parts">The parts of a template of parts.</param>
/// <param name="SortOrder">The position in the catalog.</param>
/// <param name="IsHidden">Whether it is no longer offered.</param>
/// <param name="IsDefault">Whether a new contract starts with it.</param>
public sealed record ScheduleTemplateDetails(
    Guid Id,
    string Name,
    bool IsBuiltIn,
    ScheduleTemplateKind Kind,
    IReadOnlyList<SchedulePartDetails> Parts,
    int SortOrder,
    bool IsHidden,
    bool IsDefault)
{
    /// <summary>Creates the details of a template.</summary>
    /// <param name="template">The template.</param>
    /// <param name="defaultTemplateId">The template a new contract starts with, if any.</param>
    /// <returns>The details.</returns>
    public static ScheduleTemplateDetails From(PaymentScheduleTemplate template, Guid? defaultTemplateId)
    {
        ArgumentNullException.ThrowIfNull(template);

        return new ScheduleTemplateDetails(
            template.Id,
            ScheduleTemplateName.Of(template),
            template.IsBuiltIn,
            template.Kind,
            [.. template.Parts.Select(part => new SchedulePartDetails(part.SharePercent, part.OffsetMonths, part.OffsetDays))],
            template.SortOrder,
            template.IsHidden,
            template.Id == defaultTemplateId);
    }
}

/// <summary>The catalogs a contract is priced from, with the settings of payment schedules.</summary>
/// <param name="Discounts">The discounts.</param>
/// <param name="Services">The additional services.</param>
/// <param name="ScheduleTemplates">The payment schedule templates.</param>
/// <param name="DefaultScheduleTemplateId">The template a new contract starts with, if any.</param>
/// <param name="PaymentReminderDaysBefore">Days before a part is due the customer is reminded; 0 when off.</param>
/// <param name="RemindOnDueDate">Whether the customer is also reminded on the day a part is due.</param>
/// <param name="NotifyCuratorOfOverdue">Whether the curator is told when a part becomes overdue.</param>
public sealed record PricingCatalogs(
    IReadOnlyList<DiscountDetails> Discounts,
    IReadOnlyList<AdditionalServiceDetails> Services,
    IReadOnlyList<ScheduleTemplateDetails> ScheduleTemplates,
    Guid? DefaultScheduleTemplateId,
    int PaymentReminderDaysBefore,
    bool RemindOnDueDate,
    bool NotifyCuratorOfOverdue);

/// <summary>A part of a payment schedule template, as given in a command.</summary>
/// <param name="SharePercent">The share of the price, in percent.</param>
/// <param name="OffsetMonths">The months after the start of training the part is due.</param>
/// <param name="OffsetDays">The days after that the part is due.</param>
public sealed record SchedulePartInput(decimal SharePercent, int OffsetMonths, int OffsetDays);
