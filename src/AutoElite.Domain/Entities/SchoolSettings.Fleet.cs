using AutoElite.Domain.Policies;

namespace AutoElite.Domain.Entities;

/// <summary>The rules of the school for its vehicles.</summary>
public sealed partial class SchoolSettings
{
    private List<int> _paperReminderDays = [.. FleetRules.Default.PaperReminderDays];

    /// <summary>Gets how many days before a document of a vehicle ends a reminder is sent, the longest first.</summary>
    public IReadOnlyList<int> PaperReminderDays => _paperReminderDays.AsReadOnly();

    /// <summary>Gets a value indicating whether no new windows are opened on a vehicle whose insurance has ended.</summary>
    public bool ExpiredInsuranceClosesWindows { get; private set; } = FleetRules.Default.ExpiredInsuranceClosesWindows;

    /// <summary>Gets how many kilometres before a service it counts as due soon.</summary>
    public int MaintenanceWarningKm { get; private set; } = FleetRules.Default.MaintenanceWarningKm;

    /// <summary>Gets how many days before a service it counts as due soon.</summary>
    public int MaintenanceWarningDays { get; private set; } = FleetRules.Default.MaintenanceWarningDays;

    /// <summary>Gets a value indicating whether an instructor may add entries to the journal of their own vehicle.</summary>
    public bool InstructorsKeepJournal { get; private set; } = FleetRules.Default.InstructorsKeepJournal;

    /// <summary>Gets a value indicating whether the mileage must be entered when a lesson is completed.</summary>
    public bool OdometerRequired { get; private set; } = FleetRules.Default.OdometerRequired;

    /// <summary>Gets the rules for the vehicles as one value.</summary>
    public FleetRules FleetRules => new(
        PaperReminderDays,
        ExpiredInsuranceClosesWindows,
        MaintenanceWarningKm,
        MaintenanceWarningDays,
        InstructorsKeepJournal,
        OdometerRequired);

    /// <summary>Replaces the rules for the vehicles.</summary>
    /// <param name="rules">The new rules; the reminders are kept from the longest to the shortest.</param>
    /// <returns>A failure if a value is out of range or a reminder is repeated.</returns>
    public Result UpdateFleetRules(FleetRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (!rules.IsValid())
            return Result.Failure(DomainErrors.SchoolSettings.FleetRulesOutOfRange);

        _paperReminderDays = [.. rules.PaperReminderDays.OrderDescending()];
        ExpiredInsuranceClosesWindows = rules.ExpiredInsuranceClosesWindows;
        MaintenanceWarningKm = rules.MaintenanceWarningKm;
        MaintenanceWarningDays = rules.MaintenanceWarningDays;
        InstructorsKeepJournal = rules.InstructorsKeepJournal;
        OdometerRequired = rules.OdometerRequired;

        return Result.Success();
    }
}
