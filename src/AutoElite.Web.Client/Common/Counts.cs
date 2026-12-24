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

    /// <summary>Gives a number of free windows of driving, without saying they are free, such as "3 windows".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the words.</returns>
    public static string Windows(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.WindowOne"],
            Form.Few => L["Count.WindowFew"],
            _ => L["Count.WindowMany"]
        }, count);
    }

    /// <summary>Gives a number of free windows of driving, such as "3 free windows".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the words.</returns>
    public static string FreeWindows(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.FreeWindowOne"],
            Form.Few => L["Count.FreeWindowFew"],
            _ => L["Count.FreeWindowMany"]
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

    /// <summary>Gives a number of years, such as "3 years".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Years(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.YearOne"],
            Form.Few => L["Count.YearFew"],
            _ => L["Count.YearMany"]
        }, count);
    }

    /// <summary>Gives a number of students, such as "12 students".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Students(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.StudentOne"],
            Form.Few => L["Count.StudentFew"],
            _ => L["Count.StudentMany"]
        }, count);
    }

    /// <summary>Gives a number of materials of a topic, such as "3 materials".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Materials(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.MaterialOne"],
            Form.Few => L["Count.MaterialFew"],
            _ => L["Count.MaterialMany"]
        }, count);
    }

    /// <summary>Gives a number of lessons, such as "45 lessons".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Lessons(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.LessonOne"],
            Form.Few => L["Count.LessonFew"],
            _ => L["Count.LessonMany"]
        }, count);
    }

    /// <summary>Gives a number of topics, such as "2 topics".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Topics(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.TopicOne"],
            Form.Few => L["Count.TopicFew"],
            _ => L["Count.TopicMany"]
        }, count);
    }

    /// <summary>Gives a number of open leads, such as "3 open leads".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the words.</returns>
    public static string OpenLeads(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.OpenLeadOne"],
            Form.Few => L["Count.OpenLeadFew"],
            _ => L["Count.OpenLeadMany"]
        }, count);
    }

    /// <summary>Gives a number of parts of a payment schedule, such as "3 parts".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Parts(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.PartOne"],
            Form.Few => L["Count.PartFew"],
            _ => L["Count.PartMany"]
        }, count);
    }

    /// <summary>Gives a number of months, such as "2 months".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Months(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.MonthOne"],
            Form.Few => L["Count.MonthFew"],
            _ => L["Count.MonthMany"]
        }, count);
    }

    /// <summary>Gives the word for leads after a number a field holds, such as "leads" after 10.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number in the field.</param>
    /// <returns>The word.</returns>
    public static string LeadsWord(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return FormOf(count) switch
        {
            Form.One => L["Count.LeadWordOne"],
            Form.Few => L["Count.LeadWordFew"],
            _ => L["Count.LeadWordMany"]
        };
    }

    /// <summary>Gives the word for days after a number a field holds, such as "days" after 30.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number in the field.</param>
    /// <returns>The word.</returns>
    public static string DaysWord(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return FormOf(count) switch
        {
            Form.One => L["Count.DayWordOne"],
            Form.Few => L["Count.DayWordFew"],
            _ => L["Count.DayWordMany"]
        };
    }

    /// <summary>Gives the word for sign-ins after a number a field holds, such as "sign-ins" after 3.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number in the field.</param>
    /// <returns>The word.</returns>
    public static string SignInsWord(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return FormOf(count) switch
        {
            Form.One => L["Count.SignInWordOne"],
            Form.Few => L["Count.SignInWordFew"],
            _ => L["Count.SignInWordMany"]
        };
    }

    /// <summary>Gives the word for attempts after a number a field holds, such as "attempts" after 5.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number in the field.</param>
    /// <returns>The word.</returns>
    public static string AttemptsWord(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return FormOf(count) switch
        {
            Form.One => L["Count.AttemptWordOne"],
            Form.Few => L["Count.AttemptWordFew"],
            _ => L["Count.AttemptWordMany"]
        };
    }

    /// <summary>Gives a number of conditions not met, such as "2 conditions".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Conditions(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.ConditionOne"],
            Form.Few => L["Count.ConditionFew"],
            _ => L["Count.ConditionMany"]
        }, count);
    }

    private static string Format(string text, int count) => string.Format(CultureInfo.CurrentCulture, text, count);

    /// <summary>Gives a number of ratings, such as "2 ratings".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Ratings(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.RatingOne"],
            Form.Few => L["Count.RatingFew"],
            _ => L["Count.RatingMany"]
        }, count);
    }

    /// <summary>Gives a number of files, such as "2 files".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Files(this IStringLocalizer<WebTexts> L, int count)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(FormOf(count) switch
        {
            Form.One => L["Count.FileOne"],
            Form.Few => L["Count.FileFew"],
            _ => L["Count.FileMany"]
        }, count);
    }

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
