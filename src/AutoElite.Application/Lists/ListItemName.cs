using System.Globalization;
using System.Resources;

namespace AutoElite.Application.Lists;

/// <summary>
/// The name of an item of a school list as a reader sees it: the name the school gave, or else the translation of the
/// built-in item's code into the reader's language.
/// </summary>
/// <remarks>
/// The value formats itself for the culture it is formatted with, so that a notification text filled in for a recipient
/// names the item in the recipient's language.
/// </remarks>
/// <param name="List">The list of the item.</param>
/// <param name="Code">The code of a built-in item, if it is one.</param>
/// <param name="CustomName">The name the school gave the item, if any.</param>
public sealed record ListItemName(SchoolList List, string? Code, string? CustomName) : IFormattable
{
    private static readonly ResourceManager _resources =
        new("AutoElite.Application.Common.Localization.ListTexts", typeof(ListItemName).Assembly);

    /// <summary>Gets the name of an item.</summary>
    /// <param name="item">The item.</param>
    public static ListItemName Of(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new ListItemName(item.List, item.Code, item.CustomName);
    }

    /// <summary>Gets the name in a culture.</summary>
    /// <param name="culture">The culture of the reader.</param>
    /// <exception cref="InvalidOperationException">A built-in item without a name of its own has no translation.</exception>
    public string In(CultureInfo culture)
    {
        if (CustomName is not null)
            return CustomName;

        var key = $"{List}.{Code}";

        return _resources.GetString(key, culture)
            ?? throw new InvalidOperationException($"The name of the built-in list item '{key}' is missing.");
    }

    /// <summary>Gets the name in the current culture of the request.</summary>
    public override string ToString() => In(CultureInfo.CurrentUICulture);

    /// <inheritdoc />
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        In(formatProvider as CultureInfo ?? CultureInfo.CurrentUICulture);
}
