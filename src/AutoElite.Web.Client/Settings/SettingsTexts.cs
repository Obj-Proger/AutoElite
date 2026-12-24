using System.Globalization;
using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Settings;

/// <summary>
/// The words of the settings page: spans of time, such as the reminders before a lesson, the sections, the actions of the
/// role permissions and their areas, the lists of the school and the hints of the payment methods. Each text is named
/// by its own key, so that a check of the texts finds every key in use.
/// </summary>
public static class SettingsTexts
{
    /// <summary>The choices of the reminders before a lesson, in minutes, from the latest to the earliest.</summary>
    public static readonly IReadOnlyList<int> ReminderChoices = [15, 30, 60, 120, 180, 360, 720, 1440, 2880, 4320, 10080];

    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    /// <summary>
    /// A span of time in whole days from two days on, else in hours or minutes, such as "24 h", "2 h" or "3 d".
    /// </summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="minutes">The span in minutes.</param>
    /// <returns>The span as the site shows it.</returns>
    public static string Duration(IStringLocalizer<WebTexts> L, int minutes)
    {
        ArgumentNullException.ThrowIfNull(L);

        return minutes switch
        {
            0 => L["Settings.AnyTime"],
            _ when minutes >= 2 * MinutesPerDay && minutes % MinutesPerDay == 0 => string.Format(CultureInfo.CurrentCulture, L["Settings.Days"], minutes / MinutesPerDay),
            _ when minutes % MinutesPerHour == 0 => string.Format(CultureInfo.CurrentCulture, L["Settings.Hours"], minutes / MinutesPerHour),
            _ => string.Format(CultureInfo.CurrentCulture, L["Settings.Minutes"], minutes)
        };
    }

    /// <summary>Gives the name of a section of the settings.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="section">The section.</param>
    /// <returns>The name.</returns>
    public static string SectionName(this IStringLocalizer<WebTexts> L, SettingsSection section) => section switch
    {
        SettingsSection.Site => L["SettingsSection.Site"],
        SettingsSection.Leads => L["SettingsSection.Leads"],
        SettingsSection.Money => L["SettingsSection.Money"],
        SettingsSection.Theory => L["SettingsSection.Theory"],
        SettingsSection.Practice => L["SettingsSection.Practice"],
        SettingsSection.Exams => L["SettingsSection.Exams"],
        SettingsSection.Fleet => L["SettingsSection.Fleet"],
        SettingsSection.Lists => L["SettingsSection.Lists"],
        SettingsSection.Permissions => L["SettingsSection.Permissions"],
        SettingsSection.SignIn => L["SettingsSection.SignIn"],
        SettingsSection.Signature => L["SettingsSection.Signature"],
        _ => L["SettingsSection.Profile"]
    };

    /// <summary>Gives the name of an action the school allows or forbids for a role.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="permission">The action.</param>
    /// <returns>The name.</returns>
    public static string PermissionName(this IStringLocalizer<WebTexts> L, Permission? permission) => permission switch
    {
        Permission.ViewStudentContacts => L["Permission.ViewStudentContacts"],
        Permission.ChangeContractPrice => L["Permission.ChangeContractPrice"],
        Permission.TerminateContract => L["Permission.TerminateContract"],
        Permission.RefundPayments => L["Permission.RefundPayments"],
        Permission.CancelPayments => L["Permission.CancelPayments"],
        Permission.ManageDrivingBookings => L["Permission.ManageDrivingBookings"],
        Permission.ManageStudyGroups => L["Permission.ManageStudyGroups"],
        Permission.ManageUsers => L["Permission.ManageUsers"],
        Permission.ViewAnalytics => L["Permission.ViewAnalytics"],
        Permission.ViewRevenue => L["Permission.ViewRevenue"],
        Permission.ExportReports => L["Permission.ExportReports"],
        _ => permission?.ToString() ?? string.Empty
    };

    /// <summary>Gives what an action the school allows or forbids for a role covers.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="permission">The action.</param>
    /// <returns>The hint.</returns>
    public static string PermissionHint(this IStringLocalizer<WebTexts> L, Permission? permission) => permission switch
    {
        Permission.ViewStudentContacts => L["PermissionHint.ViewStudentContacts"],
        Permission.ChangeContractPrice => L["PermissionHint.ChangeContractPrice"],
        Permission.TerminateContract => L["PermissionHint.TerminateContract"],
        Permission.RefundPayments => L["PermissionHint.RefundPayments"],
        Permission.CancelPayments => L["PermissionHint.CancelPayments"],
        Permission.ManageDrivingBookings => L["PermissionHint.ManageDrivingBookings"],
        Permission.ManageStudyGroups => L["PermissionHint.ManageStudyGroups"],
        Permission.ManageUsers => L["PermissionHint.ManageUsers"],
        Permission.ViewAnalytics => L["PermissionHint.ViewAnalytics"],
        Permission.ViewRevenue => L["PermissionHint.ViewRevenue"],
        Permission.ExportReports => L["PermissionHint.ExportReports"],
        _ => string.Empty
    };

    /// <summary>Gives the name of an area of work the actions are grouped by.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="area">The area.</param>
    /// <returns>The name.</returns>
    public static string AreaName(this IStringLocalizer<WebTexts> L, PermissionArea? area) => area switch
    {
        PermissionArea.Students => L["PermissionArea.Students"],
        PermissionArea.Contracts => L["PermissionArea.Contracts"],
        PermissionArea.Payments => L["PermissionArea.Payments"],
        PermissionArea.Schedule => L["PermissionArea.Schedule"],
        PermissionArea.Users => L["PermissionArea.Users"],
        PermissionArea.Reports => L["PermissionArea.Reports"],
        _ => area?.ToString() ?? string.Empty
    };

    /// <summary>Gives the name of a list of the school.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="list">The list.</param>
    /// <returns>The name.</returns>
    public static string ListName(this IStringLocalizer<WebTexts> L, SchoolList list) => list switch
    {
        SchoolList.LostReasons => L["Lists.LostReasons"],
        SchoolList.DrivingSkills => L["Lists.DrivingSkills"],
        SchoolList.VehiclePapers => L["Lists.VehiclePapers"],
        SchoolList.VehicleWorks => L["Lists.VehicleWorks"],
        SchoolList.StaffPapers => L["Lists.StaffPapers"],
        _ => L["Lists.LeadSources"]
    };

    /// <summary>Gives what a list of the school is for.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="list">The list.</param>
    /// <returns>The lead of the list.</returns>
    public static string ListLead(this IStringLocalizer<WebTexts> L, SchoolList list) => list switch
    {
        SchoolList.LostReasons => L["Lists.ReasonsLead"],
        SchoolList.DrivingSkills => L["Lists.SkillsLead"],
        SchoolList.VehiclePapers => L["Lists.PapersLead"],
        SchoolList.VehicleWorks => L["Lists.WorksLead"],
        SchoolList.StaffPapers => L["Lists.StaffPapersLead"],
        _ => L["Lists.SourcesLead"]
    };

    /// <summary>Gives the heading of the column with the uses of the items of a list.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="list">The list.</param>
    /// <returns>The heading.</returns>
    public static string ListUses(this IStringLocalizer<WebTexts> L, SchoolList list) => list switch
    {
        SchoolList.DrivingSkills => L["Lists.Graded"],
        SchoolList.VehiclePapers or SchoolList.VehicleWorks or SchoolList.StaffPapers => L["Lists.Records"],
        _ => L["Lists.Used"]
    };

    /// <summary>Gives the group of the lists that a list of the school belongs to.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="list">The list.</param>
    /// <returns>The name of the group.</returns>
    public static string ListGroup(this IStringLocalizer<WebTexts> L, SchoolList list) => list switch
    {
        SchoolList.DrivingSkills => L["SettingsSection.Practice"],
        SchoolList.VehiclePapers or SchoolList.VehicleWorks => L["Lists.GroupVehicles"],
        SchoolList.StaffPapers => L["Lists.GroupStaff"],
        _ => L["Lists.GroupLeads"]
    };

    /// <summary>Gives the placeholder of a new item of a list of the school.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="list">The list.</param>
    /// <returns>The placeholder.</returns>
    public static string NewItem(this IStringLocalizer<WebTexts> L, SchoolList list) => list switch
    {
        SchoolList.LostReasons => L["Lists.NewReason"],
        SchoolList.DrivingSkills => L["Lists.NewSkill"],
        SchoolList.VehiclePapers => L["Lists.NewPaper"],
        SchoolList.VehicleWorks => L["Lists.NewWork"],
        SchoolList.StaffPapers => L["Lists.NewPaper"],
        _ => L["Lists.NewSource"]
    };

    /// <summary>Gives how a payment method works at the school.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="method">The payment method.</param>
    /// <returns>The hint.</returns>
    public static string MethodHint(this IStringLocalizer<WebTexts> L, PaymentMethod? method) => method switch
    {
        PaymentMethod.Cash => L["MethodHint.Cash"],
        PaymentMethod.BankCard => L["MethodHint.BankCard"],
        PaymentMethod.BankTransfer => L["MethodHint.BankTransfer"],
        _ => L["MethodHint.Online"]
    };
}
