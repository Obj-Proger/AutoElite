using System.Globalization;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Common;

/// <summary>
/// Numbers with the word they count, in the form the language asks for: Russian has three forms (1 день, 2 дня, 5 дней),
/// English two. Each form is a text of its own, named by its own key.
/// </summary>
public static class Counts
{
    // The forms of a counted word.
    private enum Form
    {
        One,
        Few,
        Many
    }

    /// <summary>Gives a number of days, such as "30 days".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Days(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.DayOne"],
            Form.Few => L["Count.DayFew"],
            _ => L["Count.DayMany"]
        }, count);
    }

    /// <summary>Gives a number of minutes, such as "12 minutes".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Minutes(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.MinuteOne"],
            Form.Few => L["Count.MinuteFew"],
            _ => L["Count.MinuteMany"]
        }, count);
    }

    /// <summary>Gives a number of signed-in devices, such as "2 sessions".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Sessions(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.SessionOne"],
            Form.Few => L["Count.SessionFew"],
            _ => L["Count.SessionMany"]
        }, count);
    }

    private static string Format(string text, int count) => string.Format(CultureInfo.CurrentCulture, text, count);

    // The form of the word for the number, by the rules of the language of the site.
    private static Form FormOf(int count)
    {
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ru")
            return count == 1 ? Form.One : Form.Many;

        var lastTwo = Math.Abs(count) % 100;
        var last = lastTwo % 10;

        return last == 1 && lastTwo != 11 ? Form.One
            : last is >= 2 and <= 4 && lastTwo is < 12 or > 14 ? Form.Few
            : Form.Many;
    }
}
