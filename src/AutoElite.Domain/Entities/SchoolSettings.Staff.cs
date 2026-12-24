using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Domain.Entities;

/// <summary>The rules of the school for its staff.</summary>
public sealed partial class SchoolSettings
{
    private List<int> _staffPaperReminderDays = [.. StaffRules.Default.PaperReminderDays];
    private List<UserRole> _rolesWithPapers = [.. StaffRules.Default.RolesWithPapers];

    /// <summary>Gets how many days before a document of the staff ends a reminder is sent, the longest first.</summary>
    public IReadOnlyList<int> StaffPaperReminderDays => _staffPaperReminderDays.AsReadOnly();

    /// <summary>Gets the roles whose documents the school keeps.</summary>
    public IReadOnlyList<UserRole> RolesWithPapers => _rolesWithPapers.AsReadOnly();

    /// <summary>Gets a value indicating whether no new windows open for an instructor whose driving licence has ended.</summary>
    public bool ExpiredLicenceClosesWindows { get; private set; } = StaffRules.Default.ExpiredLicenceClosesWindows;

    /// <summary>Gets a value indicating whether an administrator approves vacations.</summary>
    public bool VacationNeedsApproval { get; private set; } = StaffRules.Default.VacationNeedsApproval;

    /// <summary>Gets a value indicating whether the pay is worked out, or only the hours.</summary>
    public bool CountsPay { get; private set; } = StaffRules.Default.CountsPay;

    /// <summary>Gets a value indicating whether a member of the staff sees their own hours.</summary>
    public bool StaffSeeHours { get; private set; } = StaffRules.Default.StaffSeeHours;

    /// <summary>Gets a value indicating whether a member of the staff sees their own pay.</summary>
    public bool StaffSeePay { get; private set; } = StaffRules.Default.StaffSeePay;

    /// <summary>Gets the rules for the staff as one value.</summary>
    public StaffRules StaffRules => new(
        StaffPaperReminderDays,
        RolesWithPapers,
        ExpiredLicenceClosesWindows,
        VacationNeedsApproval,
        CountsPay,
        StaffSeeHours,
        StaffSeePay);

    /// <summary>Replaces the rules for the staff.</summary>
    /// <param name="rules">The new rules; the reminders are kept from the longest to the shortest.</param>
    /// <returns>A failure if a value is out of range or repeated.</returns>
    public Result UpdateStaffRules(StaffRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (!rules.IsValid())
            return Result.Failure(DomainErrors.SchoolSettings.StaffRulesOutOfRange);

        _staffPaperReminderDays = [.. rules.PaperReminderDays.OrderDescending()];
        _rolesWithPapers = [.. rules.RolesWithPapers.Order()];
        ExpiredLicenceClosesWindows = rules.ExpiredLicenceClosesWindows;
        VacationNeedsApproval = rules.VacationNeedsApproval;
        CountsPay = rules.CountsPay;
        StaffSeeHours = rules.StaffSeeHours;
        StaffSeePay = rules.StaffSeePay;

        return Result.Success();
    }
}
