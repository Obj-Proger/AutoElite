using System.Globalization;

namespace AutoElite.Web.Common;

/// <summary>How the site writes the names of people.</summary>
internal static class People
{
    /// <summary>Gives the full name, last name first, as the lists and cards of the school show it.</summary>
    /// <param name="lastName">The last name.</param>
    /// <param name="firstName">The first name.</param>
    /// <param name="middleName">The middle name, if any.</param>
    /// <returns>The full name.</returns>
    public static string FullName(string? lastName, string? firstName, string? middleName) =>
        string.Join(' ', new[] { lastName, firstName, middleName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>Gives the initials of a name for an avatar: the first letters of its first two words.</summary>
    /// <param name="name">The name, first name first or last name first.</param>
    /// <returns>Up to two capital letters.</returns>
    public static string Initials(string? name) =>
        string.Concat((name ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(2)
            .Select(word => char.ToUpper(word[0], CultureInfo.CurrentCulture)));

    /// <summary>Gives the last name with the initials, such as «Смирнова Е. В.», as a card shows a party briefly.</summary>
    /// <param name="lastName">The last name.</param>
    /// <param name="firstName">The first name.</param>
    /// <param name="middleName">The middle name, if any.</param>
    /// <returns>The short name.</returns>
    public static string ShortName(string? lastName, string? firstName, string? middleName) =>
        string.Join(' ', new[] { lastName?.Trim(), Initial(firstName), Initial(middleName) }.Where(part => !string.IsNullOrEmpty(part)));

    private static string? Initial(string? name) =>
        string.IsNullOrWhiteSpace(name) ? null : $"{char.ToUpper(name.Trim()[0], CultureInfo.CurrentCulture)}.";
}
