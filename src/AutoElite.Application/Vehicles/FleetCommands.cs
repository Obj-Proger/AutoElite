using AutoElite.Application.Common.Localization;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;
using AutoElite.Application.Notifications;
using AutoElite.Application.Users;

namespace AutoElite.Application.Vehicles;

/// <summary>Gives a vehicle to an instructor to look after, or makes it shared.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="InstructorId">The driving instructor; empty to share the vehicle.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record AssignVehicleInstructorCommand(Guid VehicleId, Guid? InstructorId) : ICommand;

/// <summary>Handles <see cref="AssignVehicleInstructorCommand"/>.</summary>
internal sealed class AssignVehicleInstructorCommandHandler(VehicleAccess access, DrivingInstructors instructors)
    : ICommandHandler<AssignVehicleInstructorCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AssignVehicleInstructorCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return vehicleResult;

        var vehicle = vehicleResult.Value;
        if (command.InstructorId is { } instructorId)
        {
            var instructorResult = await instructors.CheckAsync(instructorId, vehicle.BranchId, cancellationToken);
            if (instructorResult.IsFailure)
                return instructorResult;
        }

        return vehicle.AssignTo(command.InstructorId);
    }
}

/// <summary>Records the mileage of a vehicle: by an administrator or the instructor who looks after it.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="OdometerKm">The reading of the odometer.</param>
/// <param name="IsCorrection">
/// Whether the reading corrects one recorded by mistake and may therefore be below it; only for administrators.
/// </param>
[RequireRoles(UserRole.Administrator, UserRole.DrivingInstructor)]
public sealed record RecordVehicleOdometerCommand(Guid VehicleId, int OdometerKm, bool IsCorrection = false) : ICommand;

/// <summary>Handles <see cref="RecordVehicleOdometerCommand"/>.</summary>
internal sealed class RecordVehicleOdometerCommandHandler(VehicleAccess access, TimeProvider timeProvider)
    : ICommandHandler<RecordVehicleOdometerCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RecordVehicleOdometerCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadForJournalAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return vehicleResult;

        if (command.IsCorrection && !access.MayManage)
            return Result.Failure(ApplicationErrors.Auth.Forbidden);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        return command.IsCorrection
            ? vehicleResult.Value.CorrectOdometer(command.OdometerKm, utcNow)
            : vehicleResult.Value.RecordOdometer(command.OdometerKm, utcNow);
    }
}

/// <summary>
/// Sends a vehicle to a repair, or changes its days. The free windows on those days close, and the office is told of the
/// booked lessons that need another vehicle or time.
/// </summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="From">The first day without the vehicle.</param>
/// <param name="Until">The day it is expected back.</param>
/// <param name="Reason">Why it is repaired, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SendVehicleToRepairCommand(Guid VehicleId, DateOnly From, DateOnly Until, string? Reason)
    : ICommand<VehicleChangeSummary>;

/// <summary>Handles <see cref="SendVehicleToRepairCommand"/>.</summary>
internal sealed class SendVehicleToRepairCommandHandler(VehicleAccess access, VehicleChanges changes)
    : ICommandHandler<SendVehicleToRepairCommand, VehicleChangeSummary>
{
    /// <inheritdoc />
    public async Task<Result<VehicleChangeSummary>> Handle(SendVehicleToRepairCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return Result.Failure<VehicleChangeSummary>(vehicleResult.Error);

        var result = vehicleResult.Value.SendToRepair(command.From, command.Until, command.Reason);

        return result.IsSuccess
            ? await changes.ApplyAsync(vehicleResult.Value, cancellationToken)
            : Result.Failure<VehicleChangeSummary>(result.Error);
    }
}

/// <summary>
/// Returns a vehicle from its repair, or calls off one that is only planned; the windows closed for the repair open again.
/// </summary>
/// <param name="VehicleId">The vehicle.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ReturnVehicleFromRepairCommand(Guid VehicleId) : ICommand<VehicleChangeSummary>;

/// <summary>Handles <see cref="ReturnVehicleFromRepairCommand"/>.</summary>
internal sealed class ReturnVehicleFromRepairCommandHandler(VehicleAccess access, VehicleChanges changes)
    : ICommandHandler<ReturnVehicleFromRepairCommand, VehicleChangeSummary>
{
    /// <inheritdoc />
    public async Task<Result<VehicleChangeSummary>> Handle(
        ReturnVehicleFromRepairCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return Result.Failure<VehicleChangeSummary>(vehicleResult.Error);

        var result = vehicleResult.Value.ReturnFromRepair();

        return result.IsSuccess
            ? await changes.ApplyAsync(vehicleResult.Value, cancellationToken)
            : Result.Failure<VehicleChangeSummary>(result.Error);
    }
}

/// <summary>Counts what a repair on these days would do: the free windows that close and the lessons left to move.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="From">The first day without the vehicle.</param>
/// <param name="Until">The day it is expected back.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record PreviewVehicleRepairQuery(Guid VehicleId, DateOnly From, DateOnly Until) : IQuery<VehicleChangeSummary>;

/// <summary>Handles <see cref="PreviewVehicleRepairQuery"/>.</summary>
internal sealed class PreviewVehicleRepairQueryHandler(
    VehicleAccess access, VehicleAvailability availability, IDrivingSlotRepository slotRepository, TimeProvider timeProvider)
    : IQueryHandler<PreviewVehicleRepairQuery, VehicleChangeSummary>
{
    /// <inheritdoc />
    public async Task<Result<VehicleChangeSummary>> Handle(PreviewVehicleRepairQuery query, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(query.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return Result.Failure<VehicleChangeSummary>(vehicleResult.Error);

        var calendar = await availability.GetCalendarAsync(vehicleResult.Value, cancellationToken);
        var slots = await slotRepository.GetOfVehicleAfterAsync(
            query.VehicleId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var affected = slots
            .Where(slot => calendar.DayOf(slot.Time.StartUtc) is var day && day >= query.From && day < query.Until)
            .ToList();

        return new VehicleChangeSummary(
            affected.Count(slot => slot.Status == DrivingSlotStatus.Available),
            0,
            affected.Count(slot => slot.Status == DrivingSlotStatus.Booked));
    }
}

/// <summary>Plans a service of a vehicle, or changes the plan of the same kind of work.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="WorkId">The kind of work, an item of the school's list.</param>
/// <param name="EveryKm">How many kilometres pass between two services, if the distance counts.</param>
/// <param name="EveryMonths">How many months pass between two services, if the time counts.</param>
/// <param name="LastDoneOn">When it was last done.</param>
/// <param name="LastDoneKm">The mileage then.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record PlanVehicleMaintenanceCommand(
    Guid VehicleId, Guid WorkId, int? EveryKm, int? EveryMonths, DateOnly LastDoneOn, int LastDoneKm) : ICommand;

/// <summary>Handles <see cref="PlanVehicleMaintenanceCommand"/>.</summary>
internal sealed class PlanVehicleMaintenanceCommandHandler(
    VehicleAccess access, IListItemRepository listRepository, LocalTimes localTimes, TimeProvider timeProvider)
    : ICommandHandler<PlanVehicleMaintenanceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PlanVehicleMaintenanceCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return vehicleResult;

        var workResult = await listRepository.LoadAsync(SchoolList.VehicleWorks, command.WorkId, cancellationToken);
        if (workResult.IsFailure)
            return workResult;

        var vehicle = vehicleResult.Value;

        return vehicle.PlanMaintenance(
            command.WorkId,
            new MaintenanceInterval(command.EveryKm, command.EveryMonths),
            command.LastDoneOn,
            command.LastDoneKm,
            await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, vehicle.BranchId, cancellationToken));
    }
}

/// <summary>Stops planning a service of a vehicle; the journal keeps what was done.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="WorkId">The kind of work.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record StopVehicleMaintenanceCommand(Guid VehicleId, Guid WorkId) : ICommand;

/// <summary>Handles <see cref="StopVehicleMaintenanceCommand"/>.</summary>
internal sealed class StopVehicleMaintenanceCommandHandler(VehicleAccess access) : ICommandHandler<StopVehicleMaintenanceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(StopVehicleMaintenanceCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(command.VehicleId, cancellationToken);

        return vehicleResult.IsSuccess ? vehicleResult.Value.StopMaintenance(command.WorkId) : vehicleResult;
    }
}

/// <summary>
/// Follows a change of a vehicle through: closes and opens its windows, offers the opened ones to the waiting list and
/// tells the office of the lessons to move.
/// </summary>
internal sealed class VehicleChanges(
    VehicleAvailability availability,
    WindowOffers windowOffers,
    IUserRoleRepository roleRepository,
    Notifier notifier,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Brings the windows of the vehicle in line with the days it can be used on now.</summary>
    /// <param name="vehicle">The changed vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed, in numbers.</returns>
    public async Task<VehicleChangeSummary> ApplyAsync(Vehicle vehicle, CancellationToken cancellationToken) =>
        await ApplyAsync(await availability.GetCalendarAsync(vehicle, cancellationToken), cancellationToken);

    /// <summary>Brings the windows of a vehicle in line with the days it can be used on.</summary>
    /// <param name="calendar">The days.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed, in numbers.</returns>
    public async Task<VehicleChangeSummary> ApplyAsync(VehicleCalendar calendar, CancellationToken cancellationToken)
    {
        var vehicle = calendar.Vehicle;
        var windows = await availability.SyncWindowsAsync(calendar, cancellationToken);
        foreach (var slot in windows.Closed)
            await windowOffers.OnClosedAsync(slot.Id, cancellationToken);

        await windowOffers.OfferAsync(windows.Opened, null, cancellationToken);

        // The system closes windows day by day as terms end; the office is told only when a person changed the vehicle.
        if (windows.ToMove.Count > 0 && currentUser.UserId is { } callerId)
            await TellOfficeAsync(vehicle, windows.ToMove.Count, callerId, cancellationToken);

        return new VehicleChangeSummary(windows.Closed.Count, windows.Opened.Count, windows.ToMove.Count);
    }

    private async Task TellOfficeAsync(Vehicle vehicle, int lessons, Guid callerId, CancellationToken cancellationToken)
    {
        var managers = await roleRepository.GetActiveHoldersAsync(UserRole.Manager, vehicle.BranchId, cancellationToken);
        var administrators = await roleRepository.GetActiveHoldersAsync(UserRole.Administrator, vehicle.BranchId, cancellationToken);
        notifier.NotifyAll(
            managers.Concat(administrators).Where(user => user.Id != callerId),
            NotificationType.DrivingLessonsToMove,
            EntityReference.Create(EntityKind.Vehicle, vehicle.Id).Value,
            NotificationTexts.DrivingLessonsToMove,
            timeProvider.GetUtcNow().UtcDateTime,
            VehicleNames.Of(vehicle),
            lessons);
    }
}

/// <summary>Names vehicles in texts.</summary>
internal static class VehicleNames
{
    /// <summary>Gets the make, the model and the plate, for example <c>Lada Vesta, А100АА799</c>.</summary>
    /// <param name="vehicle">The vehicle.</param>
    public static string Of(Vehicle vehicle) =>
        vehicle.Model is null ? $"{vehicle.Make}, {vehicle.Plate.Value}" : $"{vehicle.Make} {vehicle.Model}, {vehicle.Plate.Value}";
}
