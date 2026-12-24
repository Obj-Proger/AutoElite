using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>The rules of the school for its staff: documents, absences and what the staff see of their hours and pay.</summary>
/// <param name="PaperReminderDays">How many days before a document ends a reminder is sent, the longest first.</param>
/// <param name="RolesWithPapers">The roles whose documents the school keeps.</param>
/// <param name="ExpiredLicenceClosesWindows">
/// Whether no new windows are opened for a driving instructor whose driving licence has ended.
/// </param>
/// <param name="VacationNeedsApproval">Whether an administrator approves vacations; sick leaves are in force at once.</param>
/// <param name="CountsPay">Whether the pay is worked out, or only the hours.</param>
/// <param name="StaffSeeHours">Whether a member of the staff sees their own hours.</param>
/// <param name="StaffSeePay">Whether a member of the staff sees their own pay.</param>
public sealed record StaffRules(
    IReadOnlyList<int> PaperReminderDays,
    IReadOnlyList<UserRole> RolesWithPapers,
    bool ExpiredLicenceClosesWindows,
    bool VacationNeedsApproval,
    bool CountsPay,
    bool StaffSeeHours,
    bool StaffSeePay)
{
    /// <summary>Gets the rules a school starts with.</summary>
    public static StaffRules Default { get; } =
        new([30, 7, 1], [UserRole.DrivingInstructor, UserRole.TheoryInstructor], true, true, true, true, true);

    /// <summary>Gets how many days before its end a document counts as ending soon: the longest reminder.</summary>
    public int PaperWarningDays => PaperReminderDays.Count == 0 ? 0 : PaperReminderDays.Max();

    /// <summary>Tells whether every rule is within its range and nothing is repeated.</summary>
    /// <returns><see langword="true"/> if the rules may be kept.</returns>
    public bool IsValid() =>
        FleetRules.AreValidReminders(PaperReminderDays)
        && RolesWithPapers.All(role => Enum.IsDefined(role) && role != UserRole.Student)
        && RolesWithPapers.Distinct().Count() == RolesWithPapers.Count;
}
