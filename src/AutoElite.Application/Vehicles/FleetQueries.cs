using AutoElite.Application.Common.Validation;
using AutoElite.Application.DrivingSlots;
using FluentValidation;

namespace AutoElite.Application.Vehicles;

/// <summary>
/// Reads the fleet with what needs attention: papers and services that are due, repairs and lessons to move. Managers and
/// driving instructors see the vehicles of their branches and the shared ones.
/// </summary>
/// <param name="Category">Only vehicles for this licence category.</param>
/// <param name="Transmission">Only vehicles with this gearbox.</param>
/// <param name="BranchId">Only vehicles of this branch.</param>
/// <param name="IsActive">Only vehicles in service or only those taken out of service.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor)]
public sealed record GetFleetQuery(
    LicenseCategory? Category = null,
    Transmission? Transmission = null,
    Guid? BranchId = null,
    bool? IsActive = null) : IQuery<IReadOnlyList<FleetVehicleItem>>;

/// <summary>Handles <see cref="GetFleetQuery"/>.</summary>
internal sealed class GetFleetQueryHandler(
    IVehicleQueries vehicleQueries, FleetViews views, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetFleetQuery, IReadOnlyList<FleetVehicleItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<FleetVehicleItem>>> Handle(GetFleetQuery query, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);
        if (query.BranchId is { } branchId && !scope.Includes(branchId))
            return Result.Success<IReadOnlyList<FleetVehicleItem>>([]);

        var rows = await vehicleQueries.GetFleetAsync(
            new VehicleListFilter(query.Category, query.Transmission, query.BranchId, query.IsActive),
            scope,
            timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
        var items = new List<FleetVehicleItem>(rows.Count);
        foreach (var row in rows)
            items.Add(await views.ToItemAsync(row, cancellationToken));

        return items;
    }
}

/// <summary>Reads everything the page of a vehicle shows: its papers, planned services, repair and journal.</summary>
/// <param name="VehicleId">The vehicle.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor)]
public sealed record GetVehicleCardQuery(Guid VehicleId) : IQuery<VehicleCard>;

/// <summary>Handles <see cref="GetVehicleCardQuery"/>.</summary>
internal sealed class GetVehicleCardQueryHandler(
    IVehicleQueries vehicleQueries, FleetViews views, VehicleAccess access, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetVehicleCardQuery, VehicleCard>
{
    /// <inheritdoc />
    public async Task<Result<VehicleCard>> Handle(GetVehicleCardQuery query, CancellationToken cancellationToken)
    {
        var row = await vehicleQueries.GetFleetVehicleAsync(
            query.VehicleId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (row is null || !DataScope.For(currentUser).Includes(row.Vehicle.BranchId))
            return Result.Failure<VehicleCard>(ApplicationErrors.NotFound<Vehicle>());

        var journal = await vehicleQueries.GetJournalAsync(query.VehicleId, cancellationToken);

        return new VehicleCard(
            await views.ToItemAsync(row, cancellationToken),
            await views.PastPapersAsync(row, cancellationToken),
            await views.JournalAsync(journal, cancellationToken),
            access.MayManage,
            await access.MayWriteJournalAsync(row.Aggregate, cancellationToken));
    }
}

/// <summary>
/// Reads the booked lessons that need another vehicle or time, because their vehicle is in repair, out of service or without
/// insurance that day.
/// </summary>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetLessonsToMoveQuery : IQuery<IReadOnlyList<LessonToMoveItem>>;

/// <summary>Handles <see cref="GetLessonsToMoveQuery"/>.</summary>
internal sealed class GetLessonsToMoveQueryHandler(
    IVehicleQueries vehicleQueries,
    IDrivingSlotQueries slotQueries,
    FleetViews views,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<GetLessonsToMoveQuery, IReadOnlyList<LessonToMoveItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LessonToMoveItem>>> Handle(
        GetLessonsToMoveQuery query, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var fleet = await vehicleQueries.GetFleetAsync(
            new VehicleListFilter(null, null, null, null), DataScope.For(currentUser), utcNow, cancellationToken);
        var calendars = new Dictionary<Guid, VehicleCalendar>();
        foreach (var row in fleet)
        {
            var calendar = await views.CalendarAsync(row, cancellationToken);
            if (row.BookedStartsUtc.Any(start => calendar.ObstacleAt(start) is not null))
                calendars[row.Vehicle.Id] = calendar;
        }

        if (calendars.Count == 0)
            return Result.Success<IReadOnlyList<LessonToMoveItem>>([]);

        var lessons = await slotQueries.GetBookedOfVehiclesAsync(calendars.Keys, utcNow, cancellationToken);

        return Result.Success<IReadOnlyList<LessonToMoveItem>>(
        [
            .. from lesson in lessons
            let calendar = calendars[lesson.Slot.VehicleId]
            let obstacle = calendar.ObstacleAt(lesson.Slot.StartUtc)
            where obstacle is not null
            select new LessonToMoveItem(
                lesson, obstacle.Value, obstacle == VehicleObstacle.InRepair ? calendar.Vehicle.RepairUntil : null)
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

/// <summary>Checks the filters.</summary>
internal sealed class GetFleetQueryValidator : AbstractValidator<GetFleetQuery>
{
    public GetFleetQueryValidator()
    {
        RuleFor(query => query.Category).IsInEnum().WithError(DomainErrors.Vehicle.CategoryNotDefined);
        RuleFor(query => query.Transmission).IsInEnum().WithError(DomainErrors.Vehicle.TransmissionNotDefined);
        RuleFor(query => query.BranchId).NotEqual(Guid.Empty).WithError(DomainErrors.Vehicle.BranchIdEmpty);
    }
}
