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

/// <summary>Knows on which days vehicles can be used.</summary>
internal sealed class VehicleAvailability(
    IVehiclePaperRepository paperRepository,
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
}
