using AutoElite.Application.Staff;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots;

/// <summary>
/// Keeps the free windows in step with the days their vehicles and instructors are available: a window closes while either
/// is not and opens again when both are. Booked lessons are left to the office to move.
/// </summary>
internal sealed class DrivingWindows(
    VehicleAvailability vehicles,
    InstructorAvailability instructors,
    IRepository<Vehicle> vehicleRepository,
    IDrivingSlotRepository slotRepository,
    TimeProvider timeProvider)
{
    /// <summary>Checks that an instructor and a vehicle can be used for a lesson.</summary>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="time">The time of the lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A failure that says why they cannot.</returns>
    public async Task<Result> CheckAsync(
        Guid instructorId, Vehicle vehicle, TimeInterval time, CancellationToken cancellationToken)
    {
        var vehicleObstacle = (await vehicles.GetCalendarAsync(vehicle, cancellationToken)).ObstacleAt(time.StartUtc);
        if (vehicleObstacle is not null)
        {
            return Result.Failure(vehicleObstacle switch
            {
                VehicleObstacle.InRepair => DomainErrors.Vehicle.InRepair,
                VehicleObstacle.InsuranceExpired => DomainErrors.Vehicle.InsuranceExpired,
                _ => DomainErrors.DrivingSlot.VehicleInactive
            });
        }

        return (await instructors.GetCalendarAsync(instructorId, cancellationToken)).ObstacleAt(time.StartUtc) switch
        {
            InstructorObstacle.Away => Result.Failure(ApplicationErrors.Staff.InstructorAway),
            InstructorObstacle.LicenceExpired => Result.Failure(ApplicationErrors.Staff.LicenceExpired),
            _ => Result.Success()
        };
    }

    /// <summary>Closes the windows that became free on days their vehicle or instructor is not available.</summary>
    /// <param name="slots">The slots, tracked by the unit of work.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task PauseUnusableAsync(IEnumerable<DrivingSlot> slots, CancellationToken cancellationToken)
    {
        var calendars = new Calendars(vehicles, instructors, vehicleRepository);
        foreach (var slot in slots.Where(slot => slot.Status == DrivingSlotStatus.Available))
        {
            if (!await calendars.AreFreeAsync(slot, cancellationToken))
                slot.Pause();
        }
    }

    /// <summary>Brings the windows of a vehicle in line with the days it can be used on.</summary>
    /// <param name="calendar">The days the vehicle can be used on now.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed and which booked lessons are left to move because of the vehicle.</returns>
    public async Task<WindowChanges> SyncAsync(VehicleCalendar calendar, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var calendars = new Calendars(vehicles, instructors, vehicleRepository);
        calendars.Add(calendar);

        return await SyncAsync(
            await slotRepository.GetOfVehicleAfterAsync(calendar.Vehicle.Id, utcNow, cancellationToken),
            slot => calendar.ObstacleAt(slot.Time.StartUtc) is null,
            calendars, utcNow, cancellationToken);
    }

    /// <summary>Brings the windows of an instructor in line with the days they give lessons on.</summary>
    /// <param name="calendar">The days the instructor is available on now.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed and which booked lessons are left to move because of the instructor.</returns>
    public async Task<WindowChanges> SyncAsync(InstructorCalendar calendar, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var calendars = new Calendars(vehicles, instructors, vehicleRepository);
        calendars.Add(calendar);

        return await SyncAsync(
            await slotRepository.GetOfInstructorAfterAsync(calendar.InstructorId, utcNow, cancellationToken),
            slot => calendar.ObstacleAt(slot.Time.StartUtc) is null,
            calendars, utcNow, cancellationToken);
    }

    private async Task<WindowChanges> SyncAsync(
        IReadOnlyList<DrivingSlot> slots,
        Func<DrivingSlot, bool> isSubjectFree,
        Calendars calendars,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var closed = new List<DrivingSlot>();
        var opened = new List<DrivingSlot>();
        var toMove = new List<DrivingSlot>();
        foreach (var slot in slots)
        {
            if (slot.Status == DrivingSlotStatus.Booked)
            {
                if (!isSubjectFree(slot))
                    toMove.Add(slot);

                continue;
            }

            var isUsable = isSubjectFree(slot) && await calendars.AreFreeAsync(slot, cancellationToken);
            if (slot.Status == DrivingSlotStatus.Available && !isUsable && slot.Pause().IsSuccess)
                closed.Add(slot);
            else if (slot.IsPaused && isUsable && await CanResumeAsync(slot, cancellationToken) && slot.Resume(utcNow).IsSuccess)
                opened.Add(slot);
        }

        return new WindowChanges(closed, opened, toMove);
    }

    /// <summary>The time may have been given to another window while this one was closed.</summary>
    private async Task<bool> CanResumeAsync(DrivingSlot slot, CancellationToken cancellationToken) =>
        !await slotRepository.HasOverlapAsync(slot.InstructorId, slot.VehicleId, slot.Time, slot.Id, cancellationToken);

    /// <summary>The calendars of the vehicles and instructors of the slots at hand, each worked out once.</summary>
    private sealed class Calendars(
        VehicleAvailability vehicles, InstructorAvailability instructors, IRepository<Vehicle> vehicleRepository)
    {
        private readonly Dictionary<Guid, VehicleCalendar?> _vehicleCalendars = [];
        private readonly Dictionary<Guid, InstructorCalendar> _instructorCalendars = [];

        public void Add(VehicleCalendar calendar) => _vehicleCalendars[calendar.Vehicle.Id] = calendar;

        public void Add(InstructorCalendar calendar) => _instructorCalendars[calendar.InstructorId] = calendar;

        public async Task<bool> AreFreeAsync(DrivingSlot slot, CancellationToken cancellationToken)
        {
            if (!_vehicleCalendars.TryGetValue(slot.VehicleId, out var vehicle))
            {
                vehicle = await vehicleRepository.GetByIdAsync(slot.VehicleId, cancellationToken) is { } found
                    ? await vehicles.GetCalendarAsync(found, cancellationToken)
                    : null;
                _vehicleCalendars[slot.VehicleId] = vehicle;
            }

            if (vehicle?.ObstacleAt(slot.Time.StartUtc) is not null)
                return false;

            if (!_instructorCalendars.TryGetValue(slot.InstructorId, out var instructor))
            {
                instructor = await instructors.GetCalendarAsync(slot.InstructorId, cancellationToken);
                _instructorCalendars[slot.InstructorId] = instructor;
            }

            return instructor.ObstacleAt(slot.Time.StartUtc) is null;
        }
    }
}

/// <summary>What a change of a vehicle or an instructor did to their windows.</summary>
/// <param name="Closed">The free windows closed.</param>
/// <param name="Opened">The windows opened again.</param>
/// <param name="ToMove">The booked lessons that need another vehicle, instructor or time.</param>
internal sealed record WindowChanges(
    IReadOnlyList<DrivingSlot> Closed, IReadOnlyList<DrivingSlot> Opened, IReadOnlyList<DrivingSlot> ToMove);

/// <summary>What a change of a vehicle or an instructor did to their windows, in numbers.</summary>
/// <param name="ClosedWindows">How many free windows were closed.</param>
/// <param name="OpenedWindows">How many windows were opened again.</param>
/// <param name="LessonsToMove">How many booked lessons need another vehicle, instructor or time.</param>
public sealed record WindowChangeSummary(int ClosedWindows, int OpenedWindows, int LessonsToMove)
{
    /// <summary>Gets the summary of a change that did not touch any window.</summary>
    public static WindowChangeSummary None { get; } = new(0, 0, 0);
}
