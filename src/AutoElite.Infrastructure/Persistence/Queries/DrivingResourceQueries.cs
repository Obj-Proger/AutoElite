using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Places;
using AutoElite.Application.Vehicles;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads the fleet without tracking; a school's fleet is small, so the list is read whole.</summary>
internal sealed class VehicleQueries(AutoEliteDbContext dbContext) : IVehicleQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<VehicleItem>> GetListAsync(
        VehicleListFilter filter, DataScope scope, CancellationToken cancellationToken = default)
    {
        var vehicles = dbContext.Set<Vehicle>().AsNoTracking();
        if (!scope.IsSchoolWide)
            vehicles = vehicles.Where(vehicle => vehicle.BranchId == null || scope.BranchIds.Contains(vehicle.BranchId.Value));

        if (filter.Category is { } category)
            vehicles = vehicles.Where(vehicle => vehicle.Category == category);

        if (filter.Transmission is { } transmission)
            vehicles = vehicles.Where(vehicle => vehicle.Transmission == transmission);

        if (filter.BranchId is { } branchId)
            vehicles = vehicles.Where(vehicle => vehicle.BranchId == branchId);

        if (filter.IsActive is { } isActive)
            vehicles = vehicles.Where(vehicle => vehicle.IsActive == isActive);

        return await ReadAsync(vehicles, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<VehicleItem?> GetAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
        (await ReadAsync(dbContext.Set<Vehicle>().AsNoTracking().Where(vehicle => vehicle.Id == vehicleId), cancellationToken))
            .SingleOrDefault();

    // The plate is a converted value object: it is read as such and its text taken in memory.
    private async Task<List<VehicleItem>> ReadAsync(IQueryable<Vehicle> vehicles, CancellationToken cancellationToken)
    {
        var rows = await (
                from vehicle in vehicles
                join branch in dbContext.Set<Branch>() on vehicle.BranchId equals (Guid?)branch.Id into branches
                from branch in branches.DefaultIfEmpty()
                orderby vehicle.Plate
                select new { Vehicle = vehicle, BranchName = branch == null ? null : branch.Name })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new VehicleItem(
                row.Vehicle.Id, row.Vehicle.Plate.Value, row.Vehicle.Make, row.Vehicle.Model, row.Vehicle.Year,
                row.Vehicle.Category, row.Vehicle.Transmission, row.Vehicle.BranchId, row.BranchName, row.Vehicle.IsActive))
        ];
    }
}

/// <summary>Reads places without tracking.</summary>
internal sealed class PlaceQueries(AutoEliteDbContext dbContext, TimeProvider timeProvider) : IPlaceQueries
{
    /// <summary>How many days back the lessons at a place are counted.</summary>
    private const int UsageDays = 30;

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlaceItem>> GetListAsync(
        Guid? branchId, bool? isActive, DataScope scope, CancellationToken cancellationToken = default)
    {
        var places = dbContext.Set<Place>().AsNoTracking();
        if (!scope.IsSchoolWide)
            places = places.Where(place => place.BranchId == null || scope.BranchIds.Contains(place.BranchId.Value));

        if (branchId is { } branch)
            places = places.Where(place => place.BranchId == branch);

        if (isActive is { } active)
            places = places.Where(place => place.IsActive == active);

        return await Items(places).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaceItem?> GetAsync(Guid placeId, CancellationToken cancellationToken = default) =>
        Items(dbContext.Set<Place>().AsNoTracking().Where(place => place.Id == placeId))
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<PlaceItem> Items(IQueryable<Place> places)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var monthAgo = now.AddDays(-UsageDays);

        return
            from place in places
            join branch in dbContext.Set<Branch>() on place.BranchId equals (Guid?)branch.Id into branches
            from branch in branches.DefaultIfEmpty()
            orderby place.Name, place.Id
            select new PlaceItem(
                place.Id,
                place.Name,
                place.Kind,
                place.Address.City,
                place.Address.Street,
                place.MapLink,
                place.Description,
                place.BranchId,
                branch == null ? null : branch.Name,
                place.IsActive,
                dbContext.Set<DrivingSlot>().Count(slot => slot.PlaceId == place.Id
                    && slot.Time.StartUtc > monthAgo
                    && slot.Time.StartUtc <= now
                    && (slot.Status == DrivingSlotStatus.Booked || slot.Status == DrivingSlotStatus.Completed)));
    }
}
