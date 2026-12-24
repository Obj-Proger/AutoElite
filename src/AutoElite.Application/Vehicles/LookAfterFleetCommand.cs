using AutoElite.Application.Common.Localization;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Vehicles;

/// <summary>
/// Keeps the fleet in order as time passes: reminds administrators and the instructor of a vehicle that a document ends or a
/// service is due, and closes the windows of vehicles that cannot be used any more, such as one whose repair goes on.
/// </summary>
/// <remarks>
/// A scheduled job sends it every hour; reminders go out from the morning of the branch's day, each once. Runs must not
/// overlap.
/// </remarks>
[SystemRequest]
public sealed record LookAfterFleetCommand : ICommand;

/// <summary>Handles <see cref="LookAfterFleetCommand"/>.</summary>
internal sealed class LookAfterFleetCommandHandler(
    IVehicleRepository vehicleRepository,
    IVehiclePaperRepository paperRepository,
    IListItemRepository listRepository,
    IUserRoleRepository roleRepository,
    WindowSync changes,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    Notifier notifier,
    TimeProvider timeProvider) : ICommandHandler<LookAfterFleetCommand>
{
    /// <summary>The hour of the branch's day from which reminders go out.</summary>
    public const int MorningHour = 9;

    /// <inheritdoc />
    public async Task<Result> Handle(LookAfterFleetCommand command, CancellationToken cancellationToken)
    {
        var rules = (await settingsProvider.GetAsync(cancellationToken)).FleetRules;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        // A day of slack on both sides covers the time zones of the branches; the day is checked again for each vehicle.
        var utcToday = DateOnly.FromDateTime(utcNow);
        var ending = (await paperRepository.GetEndingAsync(
            utcToday.AddDays(-1), utcToday.AddDays(rules.PaperWarningDays + 1), cancellationToken)).ToLookup(paper => paper.VehicleId);
        var names = await NamesAsync(cancellationToken);

        foreach (var vehicle in await vehicleRepository.GetInServiceAsync(cancellationToken))
        {
            await changes.ApplyAsync(vehicle, cancellationToken);

            var localNow = await localTimes.ToLocalAsync(utcNow, vehicle.BranchId, cancellationToken);
            if (localNow.Hour < MorningHour)
                continue;

            var today = DateOnly.FromDateTime(localNow);
            foreach (var paper in ending[vehicle.Id].Where(paper => paper.TryRemind(today, rules.PaperReminderDays)))
            {
                await TellAsync(
                    vehicle, NotificationType.VehiclePaperExpiring, NotificationTexts.VehiclePaperExpiring, utcNow, cancellationToken,
                    VehicleNames.Of(vehicle), names.GetValueOrDefault(paper.KindId), paper.ValidUntil);
            }

            foreach (var rule in vehicle.TakeMaintenanceReminders(today, rules))
            {
                var isOverdue = rule.RemindedOf == DueState.Overdue;
                await TellAsync(
                    vehicle, NotificationType.VehicleMaintenanceDue,
                    isOverdue ? NotificationTexts.VehicleMaintenanceOverdue : NotificationTexts.VehicleMaintenanceSoon, utcNow,
                    cancellationToken, VehicleNames.Of(vehicle), names.GetValueOrDefault(rule.WorkId));
            }
        }

        return Result.Success();
    }

    private async Task TellAsync(
        Vehicle vehicle,
        NotificationType type,
        string textName,
        DateTime utcNow,
        CancellationToken cancellationToken,
        params object?[] arguments)
    {
        var administrators = await roleRepository.GetActiveHoldersAsync(UserRole.Administrator, vehicle.BranchId, cancellationToken);
        var recipients = administrators.Select(user => user.Id);
        if (vehicle.InstructorId is { } instructorId)
            recipients = recipients.Append(instructorId);

        await notifier.NotifyAllAsync(
            recipients, type, EntityReference.Create(EntityKind.Vehicle, vehicle.Id).Value, textName, utcNow, cancellationToken, arguments);
    }

    // The names translate themselves into the language of each recipient.
    private async Task<Dictionary<Guid, ListItemName>> NamesAsync(CancellationToken cancellationToken)
    {
        var papers = await listRepository.GetListAsync(SchoolList.VehiclePapers, cancellationToken);
        var works = await listRepository.GetListAsync(SchoolList.VehicleWorks, cancellationToken);

        return papers.Concat(works).ToDictionary(item => item.Id, ListItemName.Of);
    }
}
