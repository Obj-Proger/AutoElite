using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Vehicles;

/// <summary>The days a vehicle can be used for lessons, in the time zone of its branch.</summary>
/// <param name="Vehicle">The vehicle.</param>
/// <param name="Today">The current day.</param>
/// <param name="InsuredUntil">
/// The last day of the insurance, or <see langword="null"/> if it does not limit the days: none is recorded, it has no
/// term, or the school opens windows without one.
/// </param>
/// <param name="TimeZone">The time zone the days are counted in.</param>
public sealed record VehicleCalendar(Vehicle Vehicle, DateOnly Today, DateOnly? InsuredUntil, TimeZoneInfo TimeZone)
{
    /// <summary>Works out why the vehicle cannot be used on a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The reason, or <see langword="null"/> if it can be used.</returns>
    public VehicleObstacle? ObstacleOn(DateOnly day) =>
        !Vehicle.IsActive ? VehicleObstacle.OutOfService
        : Vehicle.IsInRepairOn(day, Today) ? VehicleObstacle.InRepair
        : day > InsuredUntil ? VehicleObstacle.InsuranceExpired
        : null;

    /// <summary>Works out why the vehicle cannot be used for a lesson.</summary>
    /// <param name="startUtc">The start of the lesson, in UTC.</param>
    /// <returns>The reason, or <see langword="null"/> if it can be used.</returns>
    public VehicleObstacle? ObstacleAt(DateTime startUtc) => ObstacleOn(DayOf(startUtc));

    /// <summary>Gets the local day of a UTC time.</summary>
    /// <param name="utcTime">The time.</param>
    public DateOnly DayOf(DateTime utcTime) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcTime, DateTimeKind.Utc), TimeZone));
}

/// <summary>
/// Knows on which days vehicles can be used, and keeps their free windows in step: they close while a vehicle cannot be
/// used and open again when it can. Booked lessons are left to the office to move.
/// </summary>
internal sealed class VehicleAvailability(
    IVehiclePaperRepository paperRepository,
    IRepository<Vehicle> vehicleRepository,
    IDrivingSlotRepository slotRepository,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    /// <summary>Gets the days a vehicle can be used on.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<VehicleCalendar> GetCalendarAsync(Vehicle vehicle, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var insurance = settings.ExpiredInsuranceClosesWindows
            ? await paperRepository.GetOfKindAsync(vehicle.Id, BuiltInListItems.Insurance.Id, cancellationToken)
            : [];

        return await GetCalendarAsync(vehicle, insurance, settings.ExpiredInsuranceClosesWindows, cancellationToken);
    }

    /// <summary>Gets the days a vehicle can be used on from the papers already read.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="papers">The papers of the vehicle, of any kind.</param>
    /// <param name="insuranceCounts">Whether windows close when the insurance ends.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<VehicleCalendar> GetCalendarAsync(
        Vehicle vehicle, IEnumerable<VehiclePaper> papers, bool insuranceCounts, CancellationToken cancellationToken)
    {
        List<DateOnly?> terms =
        [
            .. papers.Where(paper => insuranceCounts && paper.KindId == BuiltInListItems.Insurance.Id).Select(paper => paper.ValidUntil)
        ];
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        return new VehicleCalendar(
            vehicle,
            await localTimes.TodayAsync(utcNow, vehicle.BranchId, cancellationToken),
            terms.Contains(null) ? null : terms.Max(),
            await localTimes.GetTimeZoneAsync(vehicle.BranchId, cancellationToken));
    }

    /// <summary>Checks that a vehicle can be used for a lesson.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="time">The time of the lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A failure that says why it cannot.</returns>
    public async Task<Result> CheckAsync(Vehicle vehicle, TimeInterval time, CancellationToken cancellationToken) =>
        (await GetCalendarAsync(vehicle, cancellationToken)).ObstacleAt(time.StartUtc) switch
        {
            VehicleObstacle.OutOfService => Result.Failure(DomainErrors.DrivingSlot.VehicleInactive),
            VehicleObstacle.InRepair => Result.Failure(DomainErrors.Vehicle.InRepair),
            VehicleObstacle.InsuranceExpired => Result.Failure(DomainErrors.Vehicle.InsuranceExpired),
            _ => Result.Success()
        };

    /// <summary>Closes the windows that became free on days their vehicle cannot be used.</summary>
    /// <param name="slots">The slots, tracked by the unit of work.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task PauseUnusableAsync(IEnumerable<DrivingSlot> slots, CancellationToken cancellationToken)
    {
        foreach (var ofVehicle in slots.Where(slot => slot.Status == DrivingSlotStatus.Available).GroupBy(slot => slot.VehicleId))
        {
            if (await vehicleRepository.GetByIdAsync(ofVehicle.Key, cancellationToken) is not { } vehicle)
                continue;

            var calendar = await GetCalendarAsync(vehicle, cancellationToken);
            foreach (var slot in ofVehicle.Where(slot => calendar.ObstacleAt(slot.Time.StartUtc) is not null))
                slot.Pause();
        }
    }

    /// <summary>
    /// Brings the windows of a vehicle in line with the days it can be used on: closes the free ones on the other days and
    /// opens those closed before.
    /// </summary>
    /// <param name="calendar">The days the vehicle can be used on now.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed and which booked lessons are left to move.</returns>
    public async Task<VehicleWindowChanges> SyncWindowsAsync(VehicleCalendar calendar, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var closed = new List<DrivingSlot>();
        var opened = new List<DrivingSlot>();
        var toMove = new List<DrivingSlot>();
        foreach (var slot in await slotRepository.GetOfVehicleAfterAsync(calendar.Vehicle.Id, utcNow, cancellationToken))
        {
            var isUsable = calendar.ObstacleAt(slot.Time.StartUtc) is null;
            if (slot.Status == DrivingSlotStatus.Booked && !isUsable)
                toMove.Add(slot);
            else if (slot.Status == DrivingSlotStatus.Available && !isUsable && slot.Pause().IsSuccess)
                closed.Add(slot);
            else if (slot.IsPaused && isUsable && await CanResumeAsync(slot, cancellationToken) && slot.Resume(utcNow).IsSuccess)
                opened.Add(slot);
        }

        return new VehicleWindowChanges(closed, opened, toMove);
    }

    /// <summary>The time may have been given to another window while this one was closed.</summary>
    private async Task<bool> CanResumeAsync(DrivingSlot slot, CancellationToken cancellationToken) =>
        !await slotRepository.HasOverlapAsync(slot.InstructorId, slot.VehicleId, slot.Time, slot.Id, cancellationToken);
}

/// <summary>What a change of a vehicle did to its windows.</summary>
/// <param name="Closed">The free windows closed.</param>
/// <param name="Opened">The windows opened again.</param>
/// <param name="ToMove">The booked lessons that need another vehicle or time.</param>
internal sealed record VehicleWindowChanges(
    IReadOnlyList<DrivingSlot> Closed, IReadOnlyList<DrivingSlot> Opened, IReadOnlyList<DrivingSlot> ToMove);

/// <summary>What a change of a vehicle did to its windows, in numbers.</summary>
/// <param name="ClosedWindows">How many free windows were closed.</param>
/// <param name="OpenedWindows">How many windows were opened again.</param>
/// <param name="LessonsToMove">How many booked lessons need another vehicle or time.</param>
public sealed record VehicleChangeSummary(int ClosedWindows, int OpenedWindows, int LessonsToMove);
