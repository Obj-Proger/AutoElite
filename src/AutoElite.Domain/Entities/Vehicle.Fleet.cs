using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>The upkeep of a vehicle: its instructor, mileage, repairs and planned services.</summary>
public sealed partial class Vehicle
{
    /// <summary>The largest mileage accepted.</summary>
    public const int MaxOdometerKm = LessonOutcome.MaxOdometerKm;

    /// <summary>The longest reason of a repair.</summary>
    public const int MaxRepairReasonLength = 500;

    /// <summary>The most planned services of a vehicle.</summary>
    public const int MaxMaintenanceRules = 20;

    private readonly List<MaintenanceRule> _maintenanceRules = [];

    /// <summary>
    /// Gets the driving instructor who looks after the vehicle, or <see langword="null"/> if it is shared; other
    /// instructors may still open windows on it.
    /// </summary>
    public Guid? InstructorId { get; private set; }

    /// <summary>Gets the mileage last recorded, or <see langword="null"/> if none is.</summary>
    public int? OdometerKm { get; private set; }

    /// <summary>Gets when the mileage was last recorded, in UTC.</summary>
    public DateTime? OdometerAtUtc { get; private set; }

    /// <summary>Gets the first day of the repair the vehicle is in or goes to, or <see langword="null"/> if none is planned.</summary>
    public DateOnly? RepairFrom { get; private set; }

    /// <summary>Gets the day the vehicle is expected back from the repair; it returns only when someone says so.</summary>
    public DateOnly? RepairUntil { get; private set; }

    /// <summary>Gets why the vehicle is repaired, if given.</summary>
    public string? RepairReason { get; private set; }

    /// <summary>Gets the planned services.</summary>
    public IReadOnlyList<MaintenanceRule> MaintenanceRules => _maintenanceRules.AsReadOnly();

    /// <summary>
    /// Tells whether the vehicle is in repair on a day. A repair that lasts longer than expected goes on, so days that
    /// have come count as days of the repair until the vehicle returns, and later ones only up to the expected return.
    /// </summary>
    /// <param name="day">The day asked about.</param>
    /// <param name="today">The current day.</param>
    /// <returns><see langword="true"/> if the vehicle cannot be used on the day.</returns>
    public bool IsInRepairOn(DateOnly day, DateOnly today) =>
        RepairFrom is { } from && day >= from && (day < RepairUntil || day <= today);

    /// <summary>Gives the vehicle to an instructor to look after, or makes it shared.</summary>
    /// <param name="instructorId">The driving instructor; checking the role is up to the caller.</param>
    /// <returns>A failure if the vehicle is out of service or the identifier is empty.</returns>
    public Result AssignTo(Guid? instructorId)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.Vehicle.CannotModifyInactive);

        if (instructorId == Guid.Empty)
            return Result.Failure(DomainErrors.Vehicle.InstructorIdEmpty);

        InstructorId = instructorId;

        return Result.Success();
    }

    /// <summary>
    /// Records the mileage, which never goes down. A reading older than the last one changes nothing: a lesson may be
    /// recorded later than the ones after it.
    /// </summary>
    /// <param name="odometerKm">The reading of the odometer.</param>
    /// <param name="readAtUtc">When it was read, in UTC.</param>
    /// <returns>A failure if the reading is out of range or below an earlier one.</returns>
    public Result RecordOdometer(int odometerKm, DateTime readAtUtc)
    {
        if (odometerKm is < 0 or > MaxOdometerKm)
            return Result.Failure(DomainErrors.Vehicle.OdometerOutOfRange);

        if (readAtUtc < OdometerAtUtc)
            return Result.Success();

        if (odometerKm < OdometerKm)
            return Result.Failure(DomainErrors.Vehicle.OdometerGoesDown);

        OdometerKm = odometerKm;
        OdometerAtUtc = readAtUtc;

        return Result.Success();
    }

    /// <summary>Corrects a mileage recorded by mistake; unlike <see cref="RecordOdometer"/> it may go down.</summary>
    /// <param name="odometerKm">The right reading.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the reading is out of range.</returns>
    public Result CorrectOdometer(int odometerKm, DateTime utcNow)
    {
        if (odometerKm is < 0 or > MaxOdometerKm)
            return Result.Failure(DomainErrors.Vehicle.OdometerOutOfRange);

        OdometerKm = odometerKm;
        OdometerAtUtc = utcNow;

        return Result.Success();
    }

    /// <summary>Sends the vehicle to a repair, or changes the days of the one planned.</summary>
    /// <param name="from">The first day without the vehicle.</param>
    /// <param name="until">The day it is expected back, which it can be used on again.</param>
    /// <param name="reason">Why it is repaired, if given.</param>
    /// <returns>A failure if the vehicle is out of service, the days are not in order or the reason is too long.</returns>
    public Result SendToRepair(DateOnly from, DateOnly until, string? reason)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.Vehicle.CannotModifyInactive);

        if (until <= from)
            return Result.Failure(DomainErrors.Vehicle.RepairEndsBeforeStart);

        var reasonResult = Guard.OptionalText(reason, MaxRepairReasonLength, DomainErrors.Vehicle.RepairReasonTooLong);
        if (reasonResult.IsFailure)
            return Result.Failure(reasonResult.Error);

        RepairFrom = from;
        RepairUntil = until;
        RepairReason = reasonResult.Value;

        return Result.Success();
    }

    /// <summary>Returns the vehicle from the repair, or calls off one that is only planned.</summary>
    /// <returns>A failure if no repair is known.</returns>
    public Result ReturnFromRepair()
    {
        if (RepairFrom is null)
            return Result.Failure(DomainErrors.Vehicle.NotInRepair);

        RepairFrom = null;
        RepairUntil = null;
        RepairReason = null;

        return Result.Success();
    }

    /// <summary>Plans a service, or changes the plan of the same kind of work.</summary>
    /// <param name="workId">The kind of work, an item of <see cref="SchoolList.VehicleWorks"/>.</param>
    /// <param name="interval">How often it is needed.</param>
    /// <param name="lastDoneOn">When it was last done; the day the vehicle was bought for a new one.</param>
    /// <param name="lastDoneKm">The mileage then.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The rule, or a failure if a value is out of range or the vehicle has too many rules.</returns>
    public Result<MaintenanceRule> PlanMaintenance(
        Guid workId, MaintenanceInterval interval, DateOnly lastDoneOn, int lastDoneKm, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(interval);

        if (lastDoneOn > today)
            return Result.Failure<MaintenanceRule>(DomainErrors.Vehicle.EventInFuture);

        if (lastDoneKm is < 0 or > MaxOdometerKm)
            return Result.Failure<MaintenanceRule>(DomainErrors.Vehicle.OdometerOutOfRange);

        if (_maintenanceRules.Find(rule => rule.WorkId == workId) is { } known)
        {
            var updateResult = known.Update(interval, lastDoneOn, lastDoneKm);

            return updateResult.IsSuccess ? known : Result.Failure<MaintenanceRule>(updateResult.Error);
        }

        if (_maintenanceRules.Count >= MaxMaintenanceRules)
            return Result.Failure<MaintenanceRule>(DomainErrors.Vehicle.TooManyMaintenanceRules);

        var ruleResult = MaintenanceRule.Create(workId, interval, lastDoneOn, lastDoneKm);
        if (ruleResult.IsSuccess)
            _maintenanceRules.Add(ruleResult.Value);

        return ruleResult;
    }

    /// <summary>Stops planning a service.</summary>
    /// <param name="workId">The kind of work.</param>
    /// <returns>A failure if it is not planned.</returns>
    public Result StopMaintenance(Guid workId) =>
        _maintenanceRules.RemoveAll(rule => rule.WorkId == workId) > 0
            ? Result.Success()
            : Result.Failure(DomainErrors.Vehicle.MaintenanceNotPlanned);

    /// <summary>
    /// Takes over what an entry of the journal says: the mileage, if it is above the known one, and the service done,
    /// from which the next one is counted.
    /// </summary>
    /// <param name="entry">An entry of the journal of this vehicle.</param>
    /// <param name="utcNow">The current UTC time.</param>
    public void Apply(VehicleEvent entry, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.OdometerKm is { } odometer && odometer > (OdometerKm ?? -1))
        {
            OdometerKm = odometer;
            OdometerAtUtc = utcNow;
        }

        if (entry.WorkId is { } workId)
            _maintenanceRules.Find(rule => rule.WorkId == workId)?.Done(entry.HappenedOn, entry.OdometerKm ?? OdometerKm ?? 0);
    }

    /// <summary>Records the reminders about planned services that are due today and have not been sent.</summary>
    /// <param name="today">The current day.</param>
    /// <param name="rules">When a service counts as due soon.</param>
    /// <returns>The services the caller must remind of.</returns>
    public IReadOnlyList<MaintenanceRule> TakeMaintenanceReminders(DateOnly today, FleetRules rules) =>
        IsActive ? [.. _maintenanceRules.Where(rule => rule.TryRemind(OdometerKm, today, rules))] : [];

    /// <summary>Tells how close the most urgent planned service is.</summary>
    /// <param name="today">The current day.</param>
    /// <param name="rules">When a service counts as due soon.</param>
    /// <returns>The state; <see cref="DueState.Fine"/> if nothing is planned.</returns>
    public DueState MaintenanceStateOn(DateOnly today, FleetRules rules) =>
        _maintenanceRules.Select(rule => rule.StateOn(OdometerKm, today, rules)).DefaultIfEmpty(DueState.Fine).Max();
}
