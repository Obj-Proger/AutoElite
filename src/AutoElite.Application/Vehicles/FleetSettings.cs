using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Vehicles;

/// <summary>The school's rules for its vehicles, as the settings page shows and edits them.</summary>
/// <param name="PaperReminderDays">How many days before a document ends a reminder is sent.</param>
/// <param name="ExpiredInsuranceClosesWindows">Whether no windows are open on a vehicle whose insurance has ended.</param>
/// <param name="MaintenanceWarningKm">How many kilometres before a service it counts as due soon.</param>
/// <param name="MaintenanceWarningDays">How many days before a service it counts as due soon.</param>
/// <param name="InstructorsKeepJournal">Whether an instructor keeps the journal of their own vehicle.</param>
/// <param name="OdometerRequired">Whether the mileage must be entered when a lesson is completed.</param>
public sealed record FleetRulesDetails(
    IReadOnlyList<int> PaperReminderDays,
    bool ExpiredInsuranceClosesWindows,
    int MaintenanceWarningKm,
    int MaintenanceWarningDays,
    bool InstructorsKeepJournal,
    bool OdometerRequired)
{
    /// <summary>Reads the rules of the settings.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The details.</returns>
    public static FleetRulesDetails From(FleetRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        return new(
            rules.PaperReminderDays, rules.ExpiredInsuranceClosesWindows, rules.MaintenanceWarningKm, rules.MaintenanceWarningDays,
            rules.InstructorsKeepJournal, rules.OdometerRequired);
    }

    /// <summary>Makes the rules of the details.</summary>
    /// <returns>The rules.</returns>
    public FleetRules ToRules() =>
        new(PaperReminderDays ?? [], ExpiredInsuranceClosesWindows, MaintenanceWarningKm, MaintenanceWarningDays,
            InstructorsKeepJournal, OdometerRequired);
}

/// <summary>Gets the school's rules for its vehicles.</summary>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor)]
public sealed record GetFleetRulesQuery : IQuery<FleetRulesDetails>;

/// <summary>Handles <see cref="GetFleetRulesQuery"/>.</summary>
internal sealed class GetFleetRulesQueryHandler(SchoolSettingsProvider settingsProvider)
    : IQueryHandler<GetFleetRulesQuery, FleetRulesDetails>
{
    /// <inheritdoc />
    public async Task<Result<FleetRulesDetails>> Handle(GetFleetRulesQuery query, CancellationToken cancellationToken) =>
        FleetRulesDetails.From((await settingsProvider.GetAsync(cancellationToken)).FleetRules);
}

/// <summary>Changes the school's rules for its vehicles.</summary>
/// <param name="Rules">The new rules.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateFleetRulesCommand(FleetRulesDetails Rules) : ICommand;

/// <summary>
/// Handles <see cref="UpdateFleetRulesCommand"/>. When the rule about expired insurance changes, the windows of every
/// vehicle follow it at once.
/// </summary>
internal sealed class UpdateFleetRulesCommandHandler(
    SchoolSettingsProvider settingsProvider, IVehicleRepository vehicleRepository, WindowSync changes)
    : ICommandHandler<UpdateFleetRulesCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateFleetRulesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Rules);

        var settings = await settingsProvider.GetAsync(cancellationToken);
        var closedBefore = settings.ExpiredInsuranceClosesWindows;
        var result = settings.UpdateFleetRules(command.Rules.ToRules());
        if (result.IsFailure || closedBefore == settings.ExpiredInsuranceClosesWindows)
            return result;

        foreach (var vehicle in await vehicleRepository.GetInServiceAsync(cancellationToken))
            await changes.ApplyAsync(vehicle, cancellationToken);

        return result;
    }
}
