using System.Globalization;
using System.Resources;

namespace AutoElite.Application.Common.Localization;

/// <summary>
/// The texts of payments that the system writes itself: what a receipt or an online payment is for, and why an online
/// payment was cancelled.
/// </summary>
internal static class PaymentTexts
{
    /// <summary>What a receipt is for; {0} is the contract number.</summary>
    public const string ReceiptTuition = "Receipt.Tuition";

    /// <summary>What an online payment is for, as the payment service shows it; {0} is the contract number.</summary>
    public const string OnlineDescription = "Online.Description";

    /// <summary>The purpose of an online payment in the school's records.</summary>
    public const string OnlinePurpose = "Online.Purpose";

    /// <summary>Why an online payment was cancelled when the payment service cancelled it.</summary>
    public const string OnlineCanceled = "Online.Canceled";

    /// <summary>Why an online payment was cancelled when the student did not pay in time.</summary>
    public const string OnlineExpired = "Online.Expired";

    /// <summary>The culture of receipts under Federal Law 54-FZ, which are written in Russian.</summary>
    public static readonly CultureInfo ReceiptCulture = CultureInfo.GetCultureInfo("ru");

    private static readonly ResourceManager _resources =
        new("AutoElite.Application.Common.Localization.PaymentTexts", typeof(PaymentTexts).Assembly);

    /// <summary>Writes a text in a culture.</summary>
    /// <param name="key">The key of the text.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="arguments">The values of its placeholders.</param>
    /// <returns>The text.</returns>
    public static string Get(string key, CultureInfo culture, params object?[] arguments)
    {
        var format = _resources.GetString(key, culture) ?? throw new InvalidOperationException($"The payment text '{key}' is missing.");

        return arguments.Length == 0 ? format : string.Format(culture, format, arguments);
    }
}
