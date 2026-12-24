using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A service a vehicle needs again and again: every so many kilometres, every so many months, or whichever comes first.
/// </summary>
/// <remarks>Belongs to a <see cref="Vehicle"/>, which has at most one rule for each kind of work.</remarks>
public sealed class MaintenanceRule : BaseEntity
{
    /// <summary>The shortest distance between two services.</summary>
    public const int MinEveryKm = 500;

    /// <summary>The longest distance between two services.</summary>
    public const int MaxEveryKm = 200_000;

    /// <summary>The longest time between two services, in months.</summary>
    public const int MaxEveryMonths = 120;

    /// <summary>Gets the kind of work, an item of <see cref="SchoolList.VehicleWorks"/>.</summary>
    public Guid WorkId { get; private set; }

    /// <summary>Gets how many kilometres pass between two services, or <see langword="null"/> if only the time counts.</summary>
    public int? EveryKm { get; private set; }

    /// <summary>Gets how many months pass between two services, or <see langword="null"/> if only the distance counts.</summary>
    public int? EveryMonths { get; private set; }

    /// <summary>Gets the day of the last service.</summary>
    public DateOnly LastDoneOn { get; private set; }

    /// <summary>Gets the mileage at the last service.</summary>
    public int LastDoneKm { get; private set; }

    /// <summary>Gets the state the last reminder was about, or <see langword="null"/> if none was sent since the last service.</summary>
    public DueState? RemindedOf { get; private set; }

    /// <summary>Gets the mileage of the next service, if the distance counts.</summary>
    public int? NextKm => LastDoneKm + EveryKm;

    /// <summary>Gets the day of the next service, if the time counts.</summary>
    public DateOnly? NextOn => EveryMonths is { } months ? LastDoneOn.AddMonths(months) : null;

    private MaintenanceRule(Guid id, Guid workId, MaintenanceInterval interval, DateOnly lastDoneOn, int lastDoneKm) : base(id)
    {
        WorkId = workId;
        EveryKm = interval.EveryKm;
        EveryMonths = interval.EveryMonths;
        LastDoneOn = lastDoneOn;
        LastDoneKm = lastDoneKm;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private MaintenanceRule()
    {
    }

    /// <summary>Tells how close the next service is: by the distance or by the time, whichever is more urgent.</summary>
    /// <param name="odometerKm">The mileage of the vehicle, or <see langword="null"/> if it is not known.</param>
    /// <param name="today">The current day.</param>
    /// <param name="rules">When a service counts as due soon.</param>
    /// <returns>The state of the service.</returns>
    public DueState StateOn(int? odometerKm, DateOnly today, FleetRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var byDistance = NextKm - odometerKm is { } leftKm
            ? leftKm < 0 ? DueState.Overdue : leftKm <= rules.MaintenanceWarningKm ? DueState.Soon : DueState.Fine
            : DueState.Fine;
        var byTime = NextOn?.DayNumber - today.DayNumber is { } leftDays
            ? leftDays < 0 ? DueState.Overdue : leftDays <= rules.MaintenanceWarningDays ? DueState.Soon : DueState.Fine
            : DueState.Fine;

        return byDistance > byTime ? byDistance : byTime;
    }

    /// <summary>
    /// Records that a reminder is sent today, if one is due that has not been sent: once when the service is due soon and
    /// once when it is overdue.
    /// </summary>
    /// <param name="odometerKm">The mileage of the vehicle, or <see langword="null"/> if it is not known.</param>
    /// <param name="today">The current day.</param>
    /// <param name="rules">When a service counts as due soon.</param>
    /// <returns><see langword="true"/> if the caller must send the reminder.</returns>
    internal bool TryRemind(int? odometerKm, DateOnly today, FleetRules rules)
    {
        var state = StateOn(odometerKm, today, rules);
        if (state == DueState.Fine || RemindedOf >= state)
            return false;

        RemindedOf = state;

        return true;
    }

    /// <summary>Creates the rule of a vehicle, which has checked the last service.</summary>
    internal static Result<MaintenanceRule> Create(Guid workId, MaintenanceInterval interval, DateOnly lastDoneOn, int lastDoneKm)
    {
        var workResult = Guard.NotEmpty(workId, DomainErrors.Vehicle.WorkIdEmpty);
        if (workResult.IsFailure)
            return Result.Failure<MaintenanceRule>(workResult.Error);

        return interval.IsValid()
            ? new MaintenanceRule(Guid.CreateVersion7(), workId, interval, lastDoneOn, lastDoneKm)
            : Result.Failure<MaintenanceRule>(DomainErrors.Vehicle.MaintenanceIntervalOutOfRange);
    }

    /// <summary>Changes how often the service is needed and when it was last done.</summary>
    internal Result Update(MaintenanceInterval interval, DateOnly lastDoneOn, int lastDoneKm)
    {
        if (!interval.IsValid())
            return Result.Failure(DomainErrors.Vehicle.MaintenanceIntervalOutOfRange);

        EveryKm = interval.EveryKm;
        EveryMonths = interval.EveryMonths;
        LastDoneOn = lastDoneOn;
        LastDoneKm = lastDoneKm;
        RemindedOf = null;

        return Result.Success();
    }

    /// <summary>Counts the next service from this one, unless a later one is known already.</summary>
    internal void Done(DateOnly doneOn, int doneKm)
    {
        if (doneOn < LastDoneOn)
            return;

        LastDoneOn = doneOn;
        LastDoneKm = Math.Max(LastDoneKm, doneKm);
        RemindedOf = null;
    }
}
