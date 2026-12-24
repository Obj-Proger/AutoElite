using System.Globalization;

namespace AutoElite.Mobile.Localization;

/// <summary>
/// Numbers with the word they count, in the form the language asks for: Russian has three forms (1 день, 2 дня, 5 дней),
/// English two. Each form is a text of its own, named by its own key.
/// </summary>
public static class AppCounts
{
    // The forms of a counted word.
    private enum Form
    {
        One,
        Few,
        Many
    }

    /// <summary>Gives a number of days, such as "30 days".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Days(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.DayOne", count),
        Form.Few => AppTexts.Format("Count.DayFew", count),
        _ => AppTexts.Format("Count.DayMany", count)
    };

    /// <summary>Gives a number of minutes, such as "12 minutes".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Minutes(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.MinuteOne", count),
        Form.Few => AppTexts.Format("Count.MinuteFew", count),
        _ => AppTexts.Format("Count.MinuteMany", count)
    };

    /// <summary>Gives a number of windows of a schedule, such as "5 windows".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Windows(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.WindowOne", count),
        Form.Few => AppTexts.Format("Count.WindowFew", count),
        _ => AppTexts.Format("Count.WindowMany", count)
    };

    /// <summary>Gives a number of free windows, such as "5 free windows".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string FreeWindows(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.FreeWindowOne", count),
        Form.Few => AppTexts.Format("Count.FreeWindowFew", count),
        _ => AppTexts.Format("Count.FreeWindowMany", count)
    };

    /// <summary>Gives how many skills are not shown, such as "2 more skills".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string MoreSkills(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.MoreSkillOne", count),
        Form.Few => AppTexts.Format("Count.MoreSkillFew", count),
        _ => AppTexts.Format("Count.MoreSkillMany", count)
    };

    /// <summary>Gives a number of lessons, such as "3 lessons".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Lessons(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.LessonOne", count),
        Form.Few => AppTexts.Format("Count.LessonFew", count),
        _ => AppTexts.Format("Count.LessonMany", count)
    };

    /// <summary>Gives a number of booked lessons of students, such as "2 booked lessons".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Bookings(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.BookingOne", count),
        Form.Few => AppTexts.Format("Count.BookingFew", count),
        _ => AppTexts.Format("Count.BookingMany", count)
    };

    /// <summary>Gives a number of comments, such as "2 comments".</summary>
    /// <param name="count">The number.</param>
    /// <returns>The number with the word.</returns>
    public static string Comments(int count) => FormOf(count) switch
    {
        Form.One => AppTexts.Format("Count.CommentOne", count),
        Form.Few => AppTexts.Format("Count.CommentFew", count),
        _ => AppTexts.Format("Count.CommentMany", count)
    };

    // The form of the word for the number, by the rules of the language of the application.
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
