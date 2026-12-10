using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Payments;

/// <summary>How payments read on the site: their status, its tone and how they were made.</summary>
public static class PaymentTexts
{
    /// <summary>Gives the name of a status of a payment.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The status.</param>
    /// <returns>The name.</returns>
    public static string StatusName(this IStringLocalizer<WebTexts> L, PaymentStatus? status) => status switch
    {
        PaymentStatus.Registered => L["PaymentStatus.Registered"],
        PaymentStatus.Refunded => L["PaymentStatus.Refunded"],
        PaymentStatus.Cancelled => L["PaymentStatus.Cancelled"],
        _ => L["PaymentStatus.Confirmed"]
    };

    /// <summary>Gives the tone of the badge of a status: the accent for a payment that waits to be confirmed.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The class of the badge.</returns>
    public static string ToneOf(PaymentStatus? status) => status switch
    {
        PaymentStatus.Registered => "accent",
        PaymentStatus.Refunded => "danger",
        PaymentStatus.Cancelled => "muted",
        _ => "success"
    };

    /// <summary>Gives the name of a way of paying, to stand on its own, such as in a column.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="method">The way of paying.</param>
    /// <returns>The name.</returns>
    public static string MethodName(this IStringLocalizer<WebTexts> L, PaymentMethod? method) => method switch
    {
        PaymentMethod.Cash => L["PaymentMethod.Cash"],
        PaymentMethod.BankCard => L["PaymentMethod.BankCard"],
        PaymentMethod.BankTransfer => L["PaymentMethod.BankTransfer"],
        _ => L["PaymentMethod.Online"]
    };
}
