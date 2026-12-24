using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The choices of the settings of the school and how they read: durations, currencies, time zones, the actions of the
/// role permissions, the lists of the school and the payment methods. Each text is named by its own key, so that a
/// check of the texts finds every key in use.
/// </summary>
internal static class SettingsTexts
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    /// <summary>Gets the choices of the time before a lesson until which a student may cancel it, in minutes.</summary>
    public static IReadOnlyList<int> NoticeChoices { get; } = [0, 60, 120, 180, 360, 720, 1440, 2160, 2880, 4320];

    /// <summary>Gets the choices of the time before a lesson when its participants are reminded, in minutes.</summary>
    public static IReadOnlyList<int> ReminderChoices { get; } = [15, 30, 60, 120, 180, 360, 720, 1440, 2880, 4320, 10080];

    /// <summary>
    /// Gets the codes of the currencies the school can choose, the rouble and the currencies of the neighbouring
    /// countries first.
    /// </summary>
    public static IReadOnlyList<string> Currencies { get; } =
    [
        "RUB", "BYN", "KZT", "UZS", "KGS", "TJS", "TMT", "AMD", "AZN", "GEL", "MDL", "UAH",
        "USD", "EUR", "GBP", "CHF", "CNY", "TRY", "AED", "JPY", "KRW"
    ];

    /// <summary>Tells a duration in the shortest whole unit, such as «24 ч» or «2 сут.».</summary>
    /// <param name="minutes">The duration in minutes.</param>
    /// <returns>The duration in words.</returns>
    public static string Duration(int minutes) => minutes switch
    {
        0 => AppTexts.Get("Settings.AnyTime"),
        _ when minutes >= 2 * MinutesPerDay && minutes % MinutesPerDay == 0 => AppTexts.Format("Settings.Days", minutes / MinutesPerDay),
        _ when minutes % MinutesPerHour == 0 => AppTexts.Format("Settings.Hours", minutes / MinutesPerHour),
        _ => AppTexts.Format("Settings.Minutes", minutes)
    };

    /// <summary>Gives the choices of a list with the current value among them, in order, when it is not one of them.</summary>
    /// <param name="choices">The choices.</param>
    /// <param name="current">The current value.</param>
    /// <returns>The choices.</returns>
    public static IReadOnlyList<int> WithCurrent(IReadOnlyList<int> choices, int current) =>
        choices.Contains(current) ? choices : [.. choices.Append(current).Order()];

    /// <summary>Gives the time zones of the device with the current one among them, ordered by their offset.</summary>
    /// <param name="current">The time zone of the school, by its identifier.</param>
    /// <returns>The identifiers of the time zones.</returns>
    public static IReadOnlyList<string> TimeZones(string? current)
    {
        var zones = TimeZoneInfo.GetSystemTimeZones()
            .Where(zone => zone.Id.Contains('/', StringComparison.Ordinal) || zone.Id == "UTC")
            .OrderBy(zone => zone.BaseUtcOffset)
            .ThenBy(zone => zone.Id, StringComparer.Ordinal)
            .Select(zone => zone.Id)
            .ToList();
        if (!string.IsNullOrWhiteSpace(current) && !zones.Contains(current))
            zones.Insert(0, current);

        return zones;
    }

    /// <summary>Tells a time zone with its offset now, such as «UTC+03:00 · Europe/Moscow».</summary>
    /// <param name="id">The identifier of the time zone.</param>
    /// <returns>The time zone in words.</returns>
    public static string TimeZone(string id)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
            return id;

        var offset = zone.GetUtcOffset(DateTimeOffset.UtcNow);
        var sign = offset < TimeSpan.Zero ? "-" : "+";

        return string.Create(CultureInfo.InvariantCulture, $"UTC{sign}{offset.Duration():hh\\:mm} · {id}");
    }

    /// <summary>Gives the name of an action the school allows or forbids for a role.</summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The text.</returns>
    public static string PermissionName(Permission? permission) => permission switch
    {
        Permission.ViewStudentContacts => AppTexts.Get("Permission.ViewStudentContacts"),
        Permission.ChangeContractPrice => AppTexts.Get("Permission.ChangeContractPrice"),
        Permission.TerminateContract => AppTexts.Get("Permission.TerminateContract"),
        Permission.RefundPayments => AppTexts.Get("Permission.RefundPayments"),
        Permission.CancelPayments => AppTexts.Get("Permission.CancelPayments"),
        Permission.ManageDrivingBookings => AppTexts.Get("Permission.ManageDrivingBookings"),
        Permission.ManageStudyGroups => AppTexts.Get("Permission.ManageStudyGroups"),
        Permission.ManageUsers => AppTexts.Get("Permission.ManageUsers"),
        Permission.ViewAnalytics => AppTexts.Get("Permission.ViewAnalytics"),
        Permission.ViewRevenue => AppTexts.Get("Permission.ViewRevenue"),
        Permission.ExportReports => AppTexts.Get("Permission.ExportReports"),
        _ => permission?.ToString() ?? string.Empty
    };

    /// <summary>Gives what an action the school allows or forbids for a role covers.</summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The text.</returns>
    public static string PermissionHint(Permission? permission) => permission switch
    {
        Permission.ViewStudentContacts => AppTexts.Get("PermissionHint.ViewStudentContacts"),
        Permission.ChangeContractPrice => AppTexts.Get("PermissionHint.ChangeContractPrice"),
        Permission.TerminateContract => AppTexts.Get("PermissionHint.TerminateContract"),
        Permission.RefundPayments => AppTexts.Get("PermissionHint.RefundPayments"),
        Permission.CancelPayments => AppTexts.Get("PermissionHint.CancelPayments"),
        Permission.ManageDrivingBookings => AppTexts.Get("PermissionHint.ManageDrivingBookings"),
        Permission.ManageStudyGroups => AppTexts.Get("PermissionHint.ManageStudyGroups"),
        Permission.ManageUsers => AppTexts.Get("PermissionHint.ManageUsers"),
        Permission.ViewAnalytics => AppTexts.Get("PermissionHint.ViewAnalytics"),
        Permission.ViewRevenue => AppTexts.Get("PermissionHint.ViewRevenue"),
        Permission.ExportReports => AppTexts.Get("PermissionHint.ExportReports"),
        _ => string.Empty
    };

    /// <summary>Gives the name of an area of work the actions are grouped by.</summary>
    /// <param name="area">The area.</param>
    /// <returns>The text.</returns>
    public static string AreaName(PermissionArea? area) => area switch
    {
        PermissionArea.Students => AppTexts.Get("PermissionArea.Students"),
        PermissionArea.Contracts => AppTexts.Get("PermissionArea.Contracts"),
        PermissionArea.Payments => AppTexts.Get("PermissionArea.Payments"),
        PermissionArea.Schedule => AppTexts.Get("PermissionArea.Schedule"),
        PermissionArea.Users => AppTexts.Get("PermissionArea.Users"),
        PermissionArea.Reports => AppTexts.Get("PermissionArea.Reports"),
        _ => area?.ToString() ?? string.Empty
    };

    /// <summary>Gives how a payment method works at the school.</summary>
    /// <param name="method">The payment method.</param>
    /// <returns>The text.</returns>
    public static string MethodHint(PaymentMethod? method) => method switch
    {
        PaymentMethod.Cash => AppTexts.Get("MethodHint.Cash"),
        PaymentMethod.BankCard => AppTexts.Get("MethodHint.BankCard"),
        PaymentMethod.BankTransfer => AppTexts.Get("MethodHint.BankTransfer"),
        _ => AppTexts.Get("MethodHint.Online")
    };

    /// <summary>Gives the name of a list of the school.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The text.</returns>
    public static string ListName(SchoolList list) => list switch
    {
        SchoolList.LostReasons => AppTexts.Get("Lists.LostReasons"),
        SchoolList.DrivingSkills => AppTexts.Get("Lists.DrivingSkills"),
        SchoolList.VehiclePapers => AppTexts.Get("Lists.VehiclePapers"),
        SchoolList.VehicleWorks => AppTexts.Get("Lists.VehicleWorks"),
        SchoolList.StaffPapers => AppTexts.Get("Lists.StaffPapers"),
        _ => AppTexts.Get("Lists.LeadSources")
    };

    /// <summary>Gives what a list of the school is for.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The text.</returns>
    public static string ListLead(SchoolList list) => list switch
    {
        SchoolList.LostReasons => AppTexts.Get("Lists.ReasonsLead"),
        SchoolList.DrivingSkills => AppTexts.Get("Lists.SkillsLead"),
        SchoolList.VehiclePapers => AppTexts.Get("Lists.PapersLead"),
        SchoolList.VehicleWorks => AppTexts.Get("Lists.WorksLead"),
        SchoolList.StaffPapers => AppTexts.Get("Lists.StaffPapersLead"),
        _ => AppTexts.Get("Lists.SourcesLead")
    };

    /// <summary>Gives the placeholder of a new item of a list of the school.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The text.</returns>
    public static string NewItem(SchoolList list) => list switch
    {
        SchoolList.LostReasons => AppTexts.Get("Lists.NewReason"),
        SchoolList.DrivingSkills => AppTexts.Get("Lists.NewSkill"),
        SchoolList.VehiclePapers or SchoolList.StaffPapers => AppTexts.Get("Lists.NewPaper"),
        SchoolList.VehicleWorks => AppTexts.Get("Lists.NewWork"),
        _ => AppTexts.Get("Lists.NewSource")
    };

    /// <summary>Gives with whom a student can book.</summary>
    /// <param name="choice">The rule.</param>
    /// <returns>The text.</returns>
    public static string InstructorChoiceName(InstructorChoice choice) => choice switch
    {
        InstructorChoice.OwnUnlessFull => AppTexts.Get("InstructorChoice.OwnUnlessFull"),
        InstructorChoice.OwnOnly => AppTexts.Get("InstructorChoice.OwnOnly"),
        _ => AppTexts.Get("InstructorChoice.OwnFirst")
    };

    /// <summary>Gives what a missed lesson costs the student.</summary>
    /// <param name="consequence">The rule.</param>
    /// <returns>The text.</returns>
    public static string MissedLessonName(MissedLessonConsequence consequence) => consequence switch
    {
        MissedLessonConsequence.ChargeService => AppTexts.Get("MissedLesson.ChargeService"),
        MissedLessonConsequence.Nothing => AppTexts.Get("MissedLesson.Nothing"),
        _ => AppTexts.Get("MissedLesson.BurnHours")
    };

    /// <summary>Gives a switched setting in words.</summary>
    /// <param name="isOn">Whether the setting is on.</param>
    /// <returns>The text.</returns>
    public static string OnOff(bool isOn) => isOn ? AppTexts.Get("Settings.On") : AppTexts.Get("Settings.Off");

    /// <summary>Gives an allowed or forbidden action in words.</summary>
    /// <param name="isGranted">Whether the action is allowed.</param>
    /// <returns>The text.</returns>
    public static string YesNo(bool isGranted) => isGranted ? AppTexts.Get("Settings.Yes") : AppTexts.Get("Settings.No");
}
