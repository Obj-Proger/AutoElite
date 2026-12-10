using AutoElite.Web.Authentication;

namespace AutoElite.Web.Layout;

/// <summary>
/// The sections of the site in the order of its menu. Each section names the roles that see it; the API checks the
/// same roles on every request, so the menu only spares a user the sections that are not for them.
/// </summary>
public static class SiteSections
{
    private static readonly string[] _staff = [WebRoles.Administrator, WebRoles.Manager];

    /// <summary>Gets every section of the site.</summary>
    public static IReadOnlyList<SiteSection> All { get; } =
    [
        new("leads", "inbox", L => L["Menu.Leads"], SiteMenuGroup.Work, _staff, SiteCounter.NewLeads),
        new("students", "graduation-cap", L => L["Menu.Students"], SiteMenuGroup.Work, _staff),
        new("payments", "wallet", L => L["Menu.Payments"], SiteMenuGroup.Work, _staff),
        new("schedule", "calendar", L => L["Menu.Schedule"], SiteMenuGroup.Work, _staff),
        new("groups", "book-open", L => L["Menu.Groups"], SiteMenuGroup.Work, _staff),
        new("users", "users", L => L["Menu.Users"], SiteMenuGroup.School, _staff)
    ];

    /// <summary>Gives the sections that a user with the given roles sees, in the order of the menu.</summary>
    /// <param name="hasRole">Tells whether the user has a role.</param>
    /// <returns>The sections of the user.</returns>
    public static IReadOnlyList<SiteSection> Of(Func<string, bool> hasRole) =>
        [.. All.Where(section => section.Roles.Any(hasRole)).OrderBy(section => section.Group)];
}
