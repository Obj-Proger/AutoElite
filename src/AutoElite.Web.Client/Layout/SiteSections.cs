using AutoElite.Web.Authentication;

namespace AutoElite.Web.Layout;

/// <summary>
/// The sections of the site in the order of its menu. Each section names the roles that see it; the API checks the
/// same roles on every request, so the menu only spares a user the sections that are not for them.
/// </summary>
public static class SiteSections
{
    private static readonly string[] _staff = [WebRoles.Administrator, WebRoles.Manager];

    private static readonly string[] _administrators = [WebRoles.Administrator];

    private static readonly string[] _staffAndTheory = [WebRoles.Administrator, WebRoles.Manager, WebRoles.TheoryInstructor];

    private static readonly string[] _staffAndInstructors =
        [WebRoles.Administrator, WebRoles.Manager, WebRoles.TheoryInstructor, WebRoles.DrivingInstructor];

    private static readonly string[] _administratorsAndDriving = [WebRoles.Administrator, WebRoles.DrivingInstructor];

    private static readonly string[] _students = [WebRoles.Student];

    /// <summary>Gets every section of the site.</summary>
    public static IReadOnlyList<SiteSection> All { get; } =
    [
        new("learning", "graduation-cap", L => L["Menu.Learning"], SiteMenuGroup.Work, _students),
        new("my-schedule", "calendar", L => L["Menu.MySchedule"], SiteMenuGroup.Work, _students),
        new("tests", "clipboard-check", L => L["Menu.Tests"], SiteMenuGroup.Work, _students),
        new("leads", "inbox", L => L["Menu.Leads"], SiteMenuGroup.Work, _staff, SiteCounter.NewLeads),
        new("students", "graduation-cap", L => L["Menu.Students"], SiteMenuGroup.Work, _staff),
        new("payments", "wallet", L => L["Menu.Payments"], SiteMenuGroup.Work, _staff),
        new("schedule", "calendar", L => L["Menu.Schedule"], SiteMenuGroup.Work, _staffAndInstructors),
        new("groups", "book-open", L => L["Menu.Groups"], SiteMenuGroup.Work, _staffAndTheory),
        new("analytics", "chart-column", L => L["Menu.Analytics"], SiteMenuGroup.Work, _staff),
        new("courses", "file-text", L => L["Menu.Courses"], SiteMenuGroup.Catalogs, _administrators),
        new("vehicles", "car", L => L["Menu.Vehicles"], SiteMenuGroup.Catalogs, _administratorsAndDriving),
        new("grounds", "navigation", L => L["Menu.Grounds"], SiteMenuGroup.Catalogs, _administratorsAndDriving),
        new("branches", "map-pin", L => L["Menu.Branches"], SiteMenuGroup.Catalogs, _administrators),
        new("users", "users", L => L["Menu.Users"], SiteMenuGroup.School, _staff),
        new("settings", "settings", L => L["Menu.Settings"], SiteMenuGroup.School, _administrators)
    ];

    /// <summary>Gives the sections that a user with the given roles sees, in the order of the menu.</summary>
    /// <param name="hasRole">Tells whether the user has a role.</param>
    /// <returns>The sections of the user.</returns>
    public static IReadOnlyList<SiteSection> Of(Func<string, bool> hasRole) =>
        [.. All.Where(section => section.Roles.Any(hasRole)).OrderBy(section => section.Group)];
}
