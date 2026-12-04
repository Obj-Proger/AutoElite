using System.Globalization;

namespace AutoElite.Application.Common.Localization;

/// <summary>
/// An amount in a notification body, written when the body is written, in the culture of the recipient: with the sign of
/// its currency, such as "15 000 ₽", with kopecks or cents only when it has them, and with a space that does not break
/// between the amount and its sign. A currency without a sign is written as its code.
/// </summary>
/// <param name="Amount">The amount.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
internal sealed record NotificationMoney(decimal Amount, string Currency) : IFormattable
{
    /// <inheritdoc />
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        var number = Amount.ToString(decimal.Round(Amount % 1, 2) == 0 ? "N0" : "N2", formatProvider ?? CultureInfo.CurrentCulture);
        var sign = Currency.ToUpperInvariant() switch
        {
            "RUB" => "₽",
            "USD" => "$",
            "EUR" => "€",
            var code => code
        };

        return $"{number} {sign}";
    }

    /// <inheritdoc />
    public override string ToString() => ToString(null, CultureInfo.CurrentCulture);
}
