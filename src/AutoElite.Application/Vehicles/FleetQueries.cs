using AutoElite.Application.Common.Validation;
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
