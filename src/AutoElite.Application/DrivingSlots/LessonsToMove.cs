using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Settings;
using AutoElite.Application.Staff;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots;

/// <summary>
/// A booked lesson that cannot take place as planned, because its vehicle or its instructor is not available that day.
/// </summary>
/// <param name="Lesson">The lesson with its booking.</param>
/// <param name="VehicleObstacle">Why the vehicle cannot be used, if it cannot.</param>
/// <param name="VehicleBackOn">The day the vehicle is expected back, if it is in repair.</param>
/// <param name="InstructorObstacle">Why the instructor cannot give the lesson, if they cannot.</param>
/// <param name="InstructorBackOn">The day the instructor is back, if they are away.</param>
public sealed record LessonToMoveItem(
    DrivingScheduleItem Lesson,
    VehicleObstacle? VehicleObstacle,
    DateOnly? VehicleBackOn,
    InstructorObstacle? InstructorObstacle,
    DateOnly? InstructorBackOn);

/// <summary>
/// Reads the booked lessons that need another vehicle, instructor or time: the vehicle is in repair, out of service or
/// without insurance that day, or the instructor is away or without a licence.
/// </summary>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetLessonsToMoveQuery : IQuery<IReadOnlyList<LessonToMoveItem>>;

/// <summary>Handles <see cref="GetLessonsToMoveQuery"/>.</summary>
internal sealed class GetLessonsToMoveQueryHandler(
    IVehicleQueries vehicleQueries,
    IDrivingSlotQueries slotQueries,
    IStaffQueries staffQueries,
    FleetViews fleetViews,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<GetLessonsToMoveQuery, IReadOnlyList<LessonToMoveItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LessonToMoveItem>>> Handle(
        GetLessonsToMoveQuery query, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var scope = DataScope.For(currentUser);
        var lessons = await slotQueries.GetBookedAfterAsync(utcNow, scope, cancellationToken);
        if (lessons.Count == 0)
            return Result.Success<IReadOnlyList<LessonToMoveItem>>([]);

        var vehicles = new Dictionary<Guid, VehicleCalendar>();
        foreach (var row in await vehicleQueries.GetFleetAsync(
            new VehicleListFilter(null, null, null, null), scope, utcNow, cancellationToken))
            vehicles[row.Vehicle.Id] = await fleetViews.CalendarAsync(row, cancellationToken);

        // An instructor of another branch may teach on a vehicle of this one, so all of them are read.
        var licenceCounts = (await settingsProvider.GetAsync(cancellationToken)).ExpiredLicenceClosesWindows;
        var instructors = new Dictionary<Guid, InstructorCalendar>();
        foreach (var row in await staffQueries.GetListAsync(
            new StaffFilter(null, UserRole.DrivingInstructor, null, null), DataScope.SchoolWide, utcNow, cancellationToken))
        {
            instructors[row.Person.Id] = StaffViews.Calendar(
                row, licenceCounts, await localTimes.GetTimeZoneAsync(row.Person.BranchId, cancellationToken));
        }

        return Result.Success<IReadOnlyList<LessonToMoveItem>>(
        [
            .. from lesson in lessons
            let vehicle = vehicles.GetValueOrDefault(lesson.Slot.VehicleId)
            let instructor = instructors.GetValueOrDefault(lesson.Slot.InstructorId)
            let vehicleObstacle = vehicle?.ObstacleAt(lesson.Slot.StartUtc)
            let instructorObstacle = instructor?.ObstacleAt(lesson.Slot.StartUtc)
            where vehicleObstacle is not null || instructorObstacle is not null
            select new LessonToMoveItem(
                lesson,
                vehicleObstacle,
                vehicleObstacle == VehicleObstacle.InRepair ? vehicle!.Vehicle.RepairUntil : null,
                instructorObstacle,
                instructorObstacle is null ? null : instructor!.BackAfter(instructor.DayOf(lesson.Slot.StartUtc)))
        ]);
    }
}

/// <summary>
/// Finds the vehicles a lesson can be given on instead of its own at the same time: of the same category and gearbox, free
/// and fit for use. The vehicles of the lesson's instructor come first.
/// </summary>
/// <param name="SlotId">The lesson.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetReplacementVehiclesQuery(Guid SlotId) : IQuery<IReadOnlyList<VehicleItem>>;

/// <summary>Handles <see cref="GetReplacementVehiclesQuery"/>.</summary>
internal sealed class GetReplacementVehiclesQueryHandler(
    DrivingSlotAccess slotAccess,
    IVehicleQueries vehicleQueries,
    IDrivingSlotQueries slotQueries,
    FleetViews views,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<GetReplacementVehiclesQuery, IReadOnlyList<VehicleItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<VehicleItem>>> Handle(
        GetReplacementVehiclesQuery query, CancellationToken cancellationToken)
    {
        var slotResult = await slotAccess.LoadManagedAsync(query.SlotId, cancellationToken);
        if (slotResult.IsFailure)
            return Result.Failure<IReadOnlyList<VehicleItem>>(slotResult.Error);

        var slot = slotResult.Value;
        var busy = (await slotQueries.GetBusyVehicleIdsAsync(slot.Time, cancellationToken)).ToHashSet();
        var fleet = await vehicleQueries.GetFleetAsync(
            new VehicleListFilter(slot.Category, slot.Transmission, null, true),
            DataScope.For(currentUser),
            timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
        var fit = new List<FleetRow>();
        foreach (var row in fleet.Where(row => row.Vehicle.Id != slot.VehicleId && !busy.Contains(row.Vehicle.Id)))
        {
            if ((await views.CalendarAsync(row, cancellationToken)).ObstacleAt(slot.Time.StartUtc) is null)
                fit.Add(row);
        }

        return Result.Success<IReadOnlyList<VehicleItem>>(
        [
            .. fit.OrderBy(row => row.Aggregate.InstructorId == slot.InstructorId ? 0 : row.Aggregate.InstructorId is null ? 1 : 2)
                .ThenBy(row => row.Vehicle.Plate, StringComparer.Ordinal)
                .Select(row => row.Vehicle)
        ]);
    }
}

/// <summary>An instructor who can give a lesson instead of its own.</summary>
/// <param name="Instructor">The instructor.</param>
/// <param name="IsStandIn">Whether they were named to stand in for the absent instructor.</param>
/// <param name="IsOwn">Whether they are the own instructor of the student.</param>
public sealed record ReplacementInstructorItem(PersonItem Instructor, bool IsStandIn, bool IsOwn);

/// <summary>
/// Finds the instructors who can give a lesson instead of its own at the same time: free, at work and with a licence. The
/// one who stands in for an absent instructor comes first, then the student's own.
/// </summary>
/// <param name="SlotId">The lesson.</param>
[RequireRoles(UserRole.Manager, UserRole.Administrator)]
public sealed record GetReplacementInstructorsQuery(Guid SlotId) : IQuery<IReadOnlyList<ReplacementInstructorItem>>;

/// <summary>Handles <see cref="GetReplacementInstructorsQuery"/>.</summary>
internal sealed class GetReplacementInstructorsQueryHandler(
    DrivingSlotAccess slotAccess,
    IStaffQueries staffQueries,
    IDrivingSlotQueries slotQueries,
    IPracticeProfileRepository profileRepository,
    InstructorAvailability availability,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<GetReplacementInstructorsQuery, IReadOnlyList<ReplacementInstructorItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ReplacementInstructorItem>>> Handle(
        GetReplacementInstructorsQuery query, CancellationToken cancellationToken)
    {
        var slotResult = await slotAccess.LoadManagedAsync(query.SlotId, cancellationToken);
        if (slotResult.IsFailure)
            return Result.Failure<IReadOnlyList<ReplacementInstructorItem>>(slotResult.Error);

        var slot = slotResult.Value;
        var absent = await availability.GetCalendarAsync(slot.InstructorId, cancellationToken);
        var standInId = absent.AbsenceOn(absent.DayOf(slot.Time.StartUtc))?.StandInId;
        var profile = slot.CurrentBooking is { } booking
            ? await profileRepository.GetOfContractAsync(booking.ContractId, cancellationToken)
            : null;

        var licenceCounts = (await settingsProvider.GetAsync(cancellationToken)).ExpiredLicenceClosesWindows;
        var busy = (await slotQueries.GetBusyInstructorIdsAsync(slot.Time, cancellationToken)).ToHashSet();
        var fit = new List<ReplacementInstructorItem>();
        foreach (var row in await staffQueries.GetListAsync(
            new StaffFilter(null, UserRole.DrivingInstructor, null, true), DataScope.For(currentUser),
            timeProvider.GetUtcNow().UtcDateTime, cancellationToken))
        {
            var calendar = StaffViews.Calendar(
                row, licenceCounts, await localTimes.GetTimeZoneAsync(row.Person.BranchId, cancellationToken));
            if (row.Person.Id == slot.InstructorId || busy.Contains(row.Person.Id) || calendar.ObstacleAt(slot.Time.StartUtc) is not null)
                continue;

            fit.Add(new ReplacementInstructorItem(
                new PersonItem(row.Person.Id, calendar.Name, row.Person.PhotoDocumentId),
                row.Person.Id == standInId,
                row.Person.Id == profile?.InstructorId));
        }

        return Result.Success<IReadOnlyList<ReplacementInstructorItem>>(
            [.. fit.OrderByDescending(item => item.IsStandIn).ThenByDescending(item => item.IsOwn)]);
    }
}
