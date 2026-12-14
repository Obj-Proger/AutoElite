using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Common;
using Microsoft.Extensions.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Contracts;

/// <summary>How contracts read on the site: their status, its tone, the gearbox, the term and the sums.</summary>
public static class ContractTexts
{
    /// <summary>Gives the name of a status of a contract, said of the student: studies, finished, terminated.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The status.</param>
    /// <returns>The name.</returns>
    public static string StatusName(this IStringLocalizer<WebTexts> L, ContractStatus? status) => status switch
    {
        ContractStatus.Completed => L["Contract.Completed"],
        ContractStatus.Terminated => L["Contract.Terminated"],
        _ => L["Contract.Active"]
    };

    /// <summary>Gives the tone of the badge of a status: the accent while the student studies.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The class of the badge.</returns>
    public static string ToneOf(ContractStatus? status) => status switch
    {
        ContractStatus.Completed => "success",
        ContractStatus.Terminated => "muted",
        _ => "accent"
    };

    /// <summary>Gives the name of a gearbox.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="transmission">The gearbox.</param>
    /// <returns>The name.</returns>
    public static string TransmissionName(this IStringLocalizer<WebTexts> L, Transmission? transmission) =>
        transmission == Transmission.Automatic ? L["Conversion.Automatic"] : L["Conversion.Manual"];

    /// <summary>Gives a day as the site shows it, with the year only when it is not the current one.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The day, such as 14 сен or 14 сен 2027.</returns>
    public static string Day(Date? day, DateOnly today)
    {
        if (day is not { } value)
            return string.Empty;

        var date = new DateOnly(value.Year, value.Month, value.Day);
        var format = date.Year == today.Year ? "d MMM" : "d MMM yyyy";

        return date.ToString(format, CultureInfo.CurrentCulture).Replace(".", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Gives the term of a contract, from its first day to its last.</summary>
    /// <param name="start">The first day.</param>
    /// <param name="end">The last day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The term, such as 14 сен – 28 фев.</returns>
    public static string Term(Date? start, Date? end, DateOnly today) => $"{Day(start, today)} – {Day(end, today)}";

    /// <summary>Gives a sum with the sign of its currency.</summary>
    /// <param name="amount">The sum.</param>
    /// <param name="currency">The ISO 4217 code of the currency.</param>
    /// <returns>The sum, such as 32 000 ₽.</returns>
    public static string Sum(double? amount, string? currency) =>
        string.Create(CultureInfo.CurrentCulture, $"{amount ?? 0:#,0.##} {Money.Symbol(currency ?? string.Empty)}").Trim();

    /// <summary>Gives the share paid of the price, from 0 to 100, for a bar.</summary>
    /// <param name="paid">The sum paid.</param>
    /// <param name="price">The price.</param>
    /// <returns>The share in percent.</returns>
    public static int PaidShare(double? paid, double? price) =>
        price is > 0 ? (int)Math.Clamp(Math.Round((paid ?? 0) * 100 / price.Value), 0, 100) : 0;
}
