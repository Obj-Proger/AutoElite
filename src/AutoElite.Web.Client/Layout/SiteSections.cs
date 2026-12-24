using System.Security.Claims;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Authentication;

namespace AutoElite.Web.Layout;

/// <summary>
/// The sections of the site in the order of its menu. Each section names the roles that see it, and the actions the school
/// must allow them, if any; the API checks the same on every request, so the menu only spares a user the sections that
/// are not for them.
/// </summary>
public static class SiteSections
{
    private static readonly string[] _staff = [WebRoles.Administrator, WebRoles.Manager];

    private static readonly string[] _administrators = [WebRoles.Administrator];

    private static readonly string[] _staffAndTheory = [WebRoles.Administrator, WebRoles.Manager, WebRoles.TheoryInstructor];

    private static readonly string[] _staffAndInstructors =
        [WebRoles.Administrator, WebRoles.Manager, WebRoles.TheoryInstructor, WebRoles.DrivingInstructor];

    private static readonly string[] _staffAndDriving = [WebRoles.Administrator, WebRoles.Manager, WebRoles.DrivingInstructor];

    private static readonly string[] _instructors = [WebRoles.TheoryInstructor, WebRoles.DrivingInstructor];

    private static readonly string[] _drivingInstructors = [WebRoles.DrivingInstructor];

    private static readonly string[] _students = [WebRoles.Student];

    private static readonly Permission[] _reports = [Permission.ViewAnalytics, Permission.ViewRevenue];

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
        new("tasks", "list-checks", L => L["Menu.Tasks"], SiteMenuGroup.Work, _staffAndInstructors, SiteCounter.Tasks),
        new("my-students", "graduation-cap", L => L["Menu.MyStudents"], SiteMenuGroup.Work, _drivingInstructors),
        new("groups", "book-open", L => L["Menu.Groups"], SiteMenuGroup.Work, _staffAndTheory),
        new("analytics", "chart-column", L => L["Menu.Analytics"], SiteMenuGroup.Work, _staff, Permissions: _reports),
        new("courses", "file-text", L => L["Menu.Courses"], SiteMenuGroup.Catalogs, _administrators),
        new("vehicles", "car", L => L["Menu.Vehicles"], SiteMenuGroup.Catalogs, _staffAndDriving, SiteCounter.Fleet),
        new("places", "map-pin", L => L["Menu.Places"], SiteMenuGroup.Catalogs, _administrators),
        new("places", "map-pin", L => L["Menu.MeetingPoints"], SiteMenuGroup.Catalogs, _drivingInstructors),
        new("branches", "home", L => L["Menu.Branches"], SiteMenuGroup.Catalogs, _administrators),
        new("staff", "users", L => L["Menu.Staff"], SiteMenuGroup.School, _staff),
        new("staff/me", "user", L => L["Menu.MyWork"], SiteMenuGroup.School, _instructors),
        new("pay/me", "wallet", L => L["Menu.MyPay"], SiteMenuGroup.School, _instructors),
        new("pay", "wallet", L => L["Menu.Pay"], SiteMenuGroup.School, _administrators),
        new("access-log", "scroll-text", L => L["Menu.AccessLog"], SiteMenuGroup.School, _administrators),
        new("settings", "settings", L => L["Menu.Settings"], SiteMenuGroup.School, _administrators)
    ];

    /// <summary>Gives the sections that a user sees, in the order of the menu.</summary>
    /// <param name="user">The signed-in user.</param>
    /// <returns>The sections of the user.</returns>
    public static IReadOnlyList<SiteSection> Of(ClaimsPrincipal user) =>
    [
        .. All
            .Where(section => section.Roles.Any(user.IsInRole) && (section.Permissions is null || section.Permissions.Any(user.Holds)))
            .OrderBy(section => section.Group)
    ];
}
