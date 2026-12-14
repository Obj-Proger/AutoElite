using AutoElite.Client.Api.Models;

namespace AutoElite.Web.Catalogs;

/// <summary>
/// The choice of the lists of the catalogs between the entries in use, those taken out of use and all of them. The
/// catalogs are short, so a list reads every entry once and keeps the choice in the address of the page.
/// </summary>
public static class CatalogStates
{
    /// <summary>The entries in use, which the list shows first.</summary>
    public const string Active = "Active";

    /// <summary>The entries taken out of use.</summary>
    public const string Closed = "Closed";

    /// <summary>Every entry.</summary>
    public const string All = "All";

    /// <summary>Gets the choices in the order of their buttons.</summary>
    public static IReadOnlyList<string> Choices { get; } = [Active, Closed, All];

    /// <summary>Gives the choice named in the address, or the entries in use when it names none.</summary>
    /// <param name="state">The choice in the address, if any.</param>
    /// <returns>The choice.</returns>
    public static string Of(string? state) => state is Closed or All ? state : Active;

    /// <summary>Tells whether an entry belongs to a choice.</summary>
    /// <param name="state">The choice.</param>
    /// <param name="isActive">Whether the entry is in use.</param>
    /// <returns><see langword="true"/> when the list shows the entry.</returns>
    public static bool Shows(string state, bool? isActive) => state switch
    {
        Active => isActive != false,
        Closed => isActive == false,
        _ => true
    };

    /// <summary>Gives the value of the address for a choice: none for the entries in use, which the list shows first.</summary>
    /// <param name="state">The choice.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public static string? InAddress(string state) => state == Active ? null : state;

    /// <summary>Gets the licence categories in the order the site offers them.</summary>
    public static IReadOnlyList<LicenseCategory> Categories { get; } = Enum.GetValues<LicenseCategory>();
}
