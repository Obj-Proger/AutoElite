namespace AutoElite.Web.Common;

/// <summary>
/// How the site writes phone numbers. The API keeps them in E.164, such as <c>+79162041833</c>; the site groups the
/// digits as people read them where the school's clients live, and keeps any other number as the API gives it.
/// </summary>
internal static class Phones
{
    /// <summary>Gives the phone number grouped for reading, such as <c>+7 916 204-18-33</c>.</summary>
    /// <param name="phone">The number in E.164, if any.</param>
    /// <returns>The grouped number, the number itself when its country is not one the site groups, or an empty text.</returns>
    public static string Format(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        if (phone[0] != '+' || !phone.AsSpan(1).ContainsOnlyAsciiDigits())
            return phone;

        var digits = phone[1..];

        return digits switch
        {
            // Russia and Kazakhstan: +7 XXX XXX-XX-XX.
            ['7', ..] when digits.Length == 11 => $"+7 {digits[1..4]} {digits[4..7]}-{digits[7..9]}-{digits[9..]}",

            // The United States and Canada: +1 XXX XXX-XXXX.
            ['1', ..] when digits.Length == 11 => $"+1 {digits[1..4]} {digits[4..7]}-{digits[7..]}",

            // Singapore: +65 XXXX XXXX.
            ['6', '5', ..] when digits.Length == 10 => $"+65 {digits[2..6]} {digits[6..]}",
            _ => phone
        };
    }
}

/// <summary>Spans of characters.</summary>
file static class SpanExtensions
{
    /// <summary>Tells whether a span is not empty and holds only the digits 0 to 9.</summary>
    /// <param name="span">The span.</param>
    /// <returns><see langword="true"/> for a number.</returns>
    public static bool ContainsOnlyAsciiDigits(this ReadOnlySpan<char> span) =>
        !span.IsEmpty && !span.ContainsAnyExceptInRange('0', '9');
}
