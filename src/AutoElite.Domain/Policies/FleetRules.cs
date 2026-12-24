using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>The rules of the school for its vehicles: reminders, expired papers and the mileage.</summary>
/// <param name="PaperReminderDays">How many days before a document ends a reminder is sent, the longest first.</param>
/// <param name="ExpiredInsuranceClosesWindows">Whether no new windows are opened on a vehicle whose insurance has ended.</param>
/// <param name="MaintenanceWarningKm">How many kilometres before a service it counts as due soon.</param>
/// <param name="MaintenanceWarningDays">How many days before a service it counts as due soon.</param>
/// <param name="InstructorsKeepJournal">Whether an instructor may add entries to the journal of their own vehicle.</param>
/// <param name="OdometerRequired">Whether an instructor must enter the mileage when completing a lesson.</param>
public sealed record FleetRules(
    IReadOnlyList<int> PaperReminderDays,
    bool ExpiredInsuranceClosesWindows,
    int MaintenanceWarningKm,
    int MaintenanceWarningDays,
    bool InstructorsKeepJournal,
    bool OdometerRequired)
{
    /// <summary>The most reminders about one document.</summary>
    public const int MaxReminders = 5;

    /// <summary>The longest time before the end of a document a reminder may be sent, in days.</summary>
    public const int MaxReminderDays = 180;

    /// <summary>The longest distance before a service at which it may count as due soon.</summary>
    public const int MaxWarningKm = 10_000;

    /// <summary>The longest time before a service at which it may count as due soon, in days.</summary>
    public const int MaxWarningDays = 90;

    /// <summary>Gets the rules a school starts with.</summary>
    public static FleetRules Default { get; } = new([30, 7, 1], true, 1000, 14, true, false);

    /// <summary>Gets how many days before its end a document counts as ending soon: the longest reminder.</summary>
    public int PaperWarningDays => PaperReminderDays.Count == 0 ? 0 : PaperReminderDays.Max();

    /// <summary>Tells whether every rule is within its range and no reminder is repeated.</summary>
    /// <returns><see langword="true"/> if the rules may be kept.</returns>
    public bool IsValid() =>
        PaperReminderDays.Count <= MaxReminders
        && PaperReminderDays.All(days => days is >= 0 and <= MaxReminderDays)
        && PaperReminderDays.Distinct().Count() == PaperReminderDays.Count
        && MaintenanceWarningKm is >= 0 and <= MaxWarningKm
        && MaintenanceWarningDays is >= 0 and <= MaxWarningDays;

    /// <summary>Tells how close the end of a document is.</summary>
    /// <param name="validUntil">The last day of the document, or <see langword="null"/> if it has no term.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The state of the term.</returns>
    public DueState StateOf(DateOnly? validUntil, DateOnly today) => validUntil switch
    {
        null => DueState.Fine,
        { } day when day < today => DueState.Overdue,
        { } day when day.DayNumber - today.DayNumber <= PaperWarningDays => DueState.Soon,
        _ => DueState.Fine
    };
}
