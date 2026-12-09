namespace AutoElite.Web.Common;

/// <summary>How sums of money are labelled on the site.</summary>
public static class Money
{
    /// <summary>Gives the sign of a currency, such as ₽ for RUB, or its code when the site has no sign for it.</summary>
    /// <param name="currency">The ISO 4217 code of the currency.</param>
    /// <returns>The sign, or the code itself.</returns>
    public static string Symbol(string currency) => currency.ToUpperInvariant() switch
    {
        "RUB" => "₽",
        "USD" => "$",
        "EUR" => "€",
        "SGD" => "S$",
        _ => currency
    };
}
