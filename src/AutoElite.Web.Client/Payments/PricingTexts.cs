using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Common;
using AutoElite.Web.Contracts;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Payments;

/// <summary>
/// How the money of contracts reads on the site: the catalogs of discounts, services and schedule templates, the parties
/// of a contract, and the settings of online payment and receipts.
/// </summary>
public static class PricingTexts
{
    /// <summary>Gives what the price of a service is for, such as "per hour".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>The words.</returns>
    public static string UnitName(this IStringLocalizer<WebTexts> L, ServiceUnit? unit) => unit switch
    {
        ServiceUnit.Hour => L["ServiceUnit.Hour"],
        ServiceUnit.Attempt => L["ServiceUnit.Attempt"],
        ServiceUnit.Exam => L["ServiceUnit.Exam"],
        _ => L["ServiceUnit.Once"]
    };

    /// <summary>Gives what a discount reduces, such as "on the course".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="scope">The scope.</param>
    /// <returns>The words.</returns>
    public static string ScopeName(this IStringLocalizer<WebTexts> L, DiscountScope? scope) =>
        scope == DiscountScope.Everything ? L["DiscountScope.Everything"] : L["DiscountScope.Course"];

    /// <summary>Gives the size of a discount: a percentage or a sum.</summary>
    /// <param name="kind">How the discount reduces the price.</param>
    /// <param name="percent">The percentage of a percent discount.</param>
    /// <param name="amount">The sum of an amount discount.</param>
    /// <param name="currency">The currency of the sum.</param>
    /// <returns>The size, such as 5% or 3 000 ₽.</returns>
    public static string DiscountSize(DiscountKind? kind, double? percent, double? amount, string? currency) =>
        kind == DiscountKind.Amount
            ? ContractTexts.Sum(amount, currency)
            : string.Create(CultureInfo.CurrentCulture, $"{percent ?? 0:0.##}%");

    /// <summary>Gives the line under the name of a discount: who it is for, until when and what it reduces.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="discount">The discount.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The line, such as "Second member of a family · on the course".</returns>
    public static string DiscountLine(this IStringLocalizer<WebTexts> L, DiscountDetails discount, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(discount);

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(discount.Description))
            parts.Add(discount.Description);
        if (discount.ValidUntil is { } until)
            parts.Add(string.Format(CultureInfo.CurrentCulture, L["Pricing.ValidUntil"], ContractTexts.Day(until, today)));
        parts.Add(L.ScopeName(discount.Scope));

        return Capitalized(string.Join(" · ", parts));
    }

    /// <summary>Gives the line under the name of a service: what it is and what its price is for.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="service">The service.</param>
    /// <returns>The line, such as "Beyond the hours of the course · per hour".</returns>
    public static string ServiceLine(this IStringLocalizer<WebTexts> L, AdditionalServiceDetails service)
    {
        ArgumentNullException.ThrowIfNull(service);

        return Capitalized(string.IsNullOrWhiteSpace(service.Description)
            ? L.UnitName(service.Unit)
            : $"{service.Description} · {L.UnitName(service.Unit)}");
    }

    /// <summary>Gives a line that starts with a capital letter.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The line with its first letter capital.</returns>
    public static string Capitalized(string line) =>
        line.Length == 0 ? line : string.Concat(char.ToUpper(line[0], CultureInfo.CurrentCulture).ToString(), line[1..]);

    /// <summary>Gives how a template spreads the price, such as "50% on signing, 50% in 30 days".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="template">The template.</param>
    /// <returns>The words.</returns>
    public static string TemplateLine(this IStringLocalizer<WebTexts> L, ScheduleTemplateDetails template)
    {
        ArgumentNullException.ThrowIfNull(template);

        if (template.Kind == ScheduleTemplateKind.Monthly)
            return L["Pricing.MonthlyLine"];

        var parts = template.Parts ?? [];
        if (parts.Count == 1 && parts[0].OffsetMonths is null or 0 && parts[0].OffsetDays is null or 0)
            return L["Pricing.AllAtOnce"];

        return string.Join(", ", parts.Select(part => string.Create(
            CultureInfo.CurrentCulture, $"{part.SharePercent ?? 0:0.##}% {L.When(part.OffsetMonths ?? 0, part.OffsetDays ?? 0)}")));
    }

    /// <summary>Gives how many parts a template makes, or that it goes by the term.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="template">The template.</param>
    /// <returns>The words, such as "3 parts".</returns>
    public static string TemplateSize(this IStringLocalizer<WebTexts> L, ScheduleTemplateDetails template)
    {
        ArgumentNullException.ThrowIfNull(template);

        return template.Kind == ScheduleTemplateKind.Monthly ? L["Pricing.ByTerm"] : L.Parts(template.Parts?.Count ?? 0);
    }

    /// <summary>Gives when a part is due after the start of training, such as "on signing" or "in 1 month".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="months">The months after the start.</param>
    /// <param name="days">The days after the months.</param>
    /// <returns>The words.</returns>
    public static string When(this IStringLocalizer<WebTexts> L, int months, int days) => (months, days) switch
    {
        (0, 0) => L["Pricing.OnSigning"],
        (_, 0) => string.Format(CultureInfo.CurrentCulture, L["Pricing.In"], L.Months(months)),
        (0, _) => string.Format(CultureInfo.CurrentCulture, L["Pricing.In"], L.Days(days)),
        _ => string.Format(CultureInfo.CurrentCulture, L["Pricing.InBoth"], L.Months(months), L.Days(days))
    };

    /// <summary>Gives who a person is to the student.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="relation">The relation.</param>
    /// <returns>The name, such as "mother".</returns>
    public static string RelationName(this IStringLocalizer<WebTexts> L, PersonRelation? relation) => relation switch
    {
        PersonRelation.Mother => L["Relation.Mother"],
        PersonRelation.Father => L["Relation.Father"],
        PersonRelation.AdoptiveParent => L["Relation.AdoptiveParent"],
        PersonRelation.Guardian => L["Relation.Guardian"],
        PersonRelation.Trustee => L["Relation.Trustee"],
        PersonRelation.Spouse => L["Relation.Spouse"],
        PersonRelation.Relative => L["Relation.Relative"],
        _ => L["Relation.Other"]
    };

    /// <summary>Gets the relations in the order the forms offer them, the legal representatives first.</summary>
    public static IReadOnlyList<PersonRelation> Relations { get; } =
    [
        PersonRelation.Mother, PersonRelation.Father, PersonRelation.AdoptiveParent, PersonRelation.Guardian,
        PersonRelation.Trustee, PersonRelation.Spouse, PersonRelation.Relative, PersonRelation.Other
    ];

    /// <summary>Tells whether a person who is this to the student represents a minor by law.</summary>
    /// <param name="relation">The relation.</param>
    /// <returns><see langword="true"/> for a parent, an adoptive parent, a guardian or a trustee.</returns>
    public static bool IsLegalRepresentative(PersonRelation? relation) => relation is PersonRelation.Mother
        or PersonRelation.Father or PersonRelation.AdoptiveParent or PersonRelation.Guardian or PersonRelation.Trustee;

    /// <summary>Gives the name of a kind of identity document.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The name.</returns>
    public static string DocumentName(this IStringLocalizer<WebTexts> L, IdentityDocumentKind? kind) => kind switch
    {
        IdentityDocumentKind.Passport => L["Document.Passport"],
        IdentityDocumentKind.ForeignPassport => L["Document.ForeignPassport"],
        IdentityDocumentKind.ResidencePermit => L["Document.ResidencePermit"],
        IdentityDocumentKind.BirthCertificate => L["Document.BirthCertificate"],
        _ => L["Document.Other"]
    };

    /// <summary>Gives the name of a payment service.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="provider">The service.</param>
    /// <returns>The name.</returns>
    public static string ProviderName(this IStringLocalizer<WebTexts> L, PaymentProvider? provider) =>
        provider == PaymentProvider.Stripe ? L["Provider.Stripe"] : L["Provider.YooKassa"];

    /// <summary>Gives the name of a tax system.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="system">The tax system.</param>
    /// <returns>The name.</returns>
    public static string TaxSystemName(this IStringLocalizer<WebTexts> L, TaxSystem? system) => system switch
    {
        TaxSystem.SimplifiedIncome => L["TaxSystem.SimplifiedIncome"],
        TaxSystem.SimplifiedIncomeMinusExpenses => L["TaxSystem.SimplifiedIncomeMinusExpenses"],
        TaxSystem.UnifiedAgricultural => L["TaxSystem.UnifiedAgricultural"],
        TaxSystem.Patent => L["TaxSystem.Patent"],
        _ => L["TaxSystem.General"]
    };

    /// <summary>Gives the name of a VAT rate.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="rate">The rate.</param>
    /// <returns>The name.</returns>
    public static string VatName(this IStringLocalizer<WebTexts> L, VatRate? rate) => rate switch
    {
        VatRate.Zero => L["Vat.Zero"],
        VatRate.Five => L["Vat.Five"],
        VatRate.Seven => L["Vat.Seven"],
        VatRate.Ten => L["Vat.Ten"],
        VatRate.TwentyTwo => L["Vat.TwentyTwo"],
        _ => L["Vat.None"]
    };

    /// <summary>Gives a part of a schedule by its number, such as "Part 2".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="number">The number of the part.</param>
    /// <returns>The words.</returns>
    public static string PartName(this IStringLocalizer<WebTexts> L, int? number) =>
        string.Format(CultureInfo.CurrentCulture, L["Installment.Name"], number ?? 0);
}
