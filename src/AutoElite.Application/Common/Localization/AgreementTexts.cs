using System.Globalization;
using System.Resources;

namespace AutoElite.Application.Common.Localization;

/// <summary>
/// The standard texts of the agreements a school publishes, from the <c>AgreementTexts</c> resources: English by default
/// and a translation for every other supported language. The school checks and changes a text before publishing it.
/// </summary>
internal static class AgreementTexts
{
    /// <summary>The agreement on the simple electronic signature: <c>{0}</c> is the name of the school.</summary>
    public const string SignatureAgreement = "SignatureAgreement.Default";

    /// <summary>Gets the agreement text resources.</summary>
    internal static ResourceManager Resources { get; } =
        new("AutoElite.Application.Common.Localization.AgreementTexts", typeof(AgreementTexts).Assembly);

    /// <summary>Gets a text in the culture and fills in its placeholders.</summary>
    /// <param name="key">The key of the text, one of the constants of this class.</param>
    /// <param name="culture">The culture of the reader.</param>
    /// <param name="arguments">The values of the placeholders, in order.</param>
    /// <exception cref="InvalidOperationException">The text is missing, which the resource tests rule out.</exception>
    public static string Format(string key, CultureInfo culture, params object?[] arguments)
    {
        var template = Resources.GetString(key, culture)
            ?? throw new InvalidOperationException($"The agreement text '{key}' is missing.");

        return string.Format(culture, template, arguments);
    }
}
