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
        VehicleListFilter filter, DataScope scope, CancellationToken cancellationToken = default) =>
        await ReadAsync(Filtered(filter, scope), cancellationToken);

    /// <inheritdoc />
    public async Task<VehicleItem?> GetAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
        (await ReadAsync(dbContext.Set<Vehicle>().AsNoTracking().Where(vehicle => vehicle.Id == vehicleId), cancellationToken))
            .SingleOrDefault();

    /// <inheritdoc />
    public async Task<IReadOnlyList<FleetRow>> GetFleetAsync(
        VehicleListFilter filter, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await ReadFleetAsync(Filtered(filter, scope), utcNow, cancellationToken);

    /// <inheritdoc />
    public async Task<FleetRow?> GetFleetVehicleAsync(Guid vehicleId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        (await ReadFleetAsync(
            dbContext.Set<Vehicle>().AsNoTracking().Where(vehicle => vehicle.Id == vehicleId), utcNow, cancellationToken))
            .SingleOrDefault();

    /// <inheritdoc />
    public async Task<IReadOnlyList<VehicleEventRow>> GetJournalAsync(Guid vehicleId, CancellationToken cancellationToken = default)
    {
        var rows = await (
                from entry in dbContext.Set<VehicleEvent>().AsNoTracking()
                join author in dbContext.Set<User>() on entry.RecordedByUserId equals author.Id
                where entry.VehicleId == vehicleId
                orderby entry.HappenedOn descending, entry.Id descending
                select new { Entry = entry, author.FullName.LastName, author.FullName.FirstName, author.FullName.MiddleName })
            .ToListAsync(cancellationToken);
        var files = await FilesAsync(EntityKind.VehicleEvent, [.. rows.Select(row => row.Entry.Id)], cancellationToken);

        return
        [
            .. rows.Select(row => new VehicleEventRow(
                row.Entry, PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!, files.GetValueOrDefault(row.Entry.Id)))
        ];
    }

    private IQueryable<Vehicle> Filtered(VehicleListFilter filter, DataScope scope)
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

        return vehicles;
    }

    // The fleet is small, so its papers and coming lessons are read whole rather than joined into every row.
    private async Task<List<FleetRow>> ReadFleetAsync(IQueryable<Vehicle> vehicles, DateTime utcNow, CancellationToken cancellationToken)
    {
        var items = await ReadAsync(vehicles, cancellationToken);
        var ids = items.ConvertAll(item => item.Id);
        var aggregates = await vehicles.Include(vehicle => vehicle.MaintenanceRules)
            .ToDictionaryAsync(vehicle => vehicle.Id, cancellationToken);
        var instructorIds = aggregates.Values.Select(vehicle => vehicle.InstructorId).OfType<Guid>().Distinct().ToList();
        var instructors = await dbContext.Set<User>().AsNoTracking()
            .Where(user => instructorIds.Contains(user.Id))
            .Select(user => new { user.Id, user.FullName.LastName, user.FullName.FirstName, user.FullName.MiddleName })
            .ToDictionaryAsync(
                user => user.Id, user => PersonNames.Format(user.LastName, user.FirstName, user.MiddleName), cancellationToken);
        var papers = await dbContext.Set<VehiclePaper>().AsNoTracking()
            .Where(paper => ids.Contains(paper.VehicleId))
            .ToListAsync(cancellationToken);
        var files = await FilesAsync(EntityKind.VehiclePaper, papers.ConvertAll(paper => paper.Id), cancellationToken);
        var papersOf = papers.ToLookup(paper => paper.VehicleId, paper => new PaperRow(paper, files.GetValueOrDefault(paper.Id)));
        var starts = (await dbContext.Set<DrivingSlot>().AsNoTracking()
                .Where(slot => ids.Contains(slot.VehicleId)
                    && slot.Status == DrivingSlotStatus.Booked
                    && slot.Time.StartUtc > utcNow)
                .Select(slot => new { slot.VehicleId, slot.Time.StartUtc })
                .ToListAsync(cancellationToken))
            .ToLookup(slot => slot.VehicleId, slot => slot.StartUtc);

        return items.ConvertAll(item =>
        {
            var aggregate = aggregates[item.Id];

            return new FleetRow(
                item,
                aggregate,
                aggregate.InstructorId is { } instructorId ? instructors.GetValueOrDefault(instructorId) : null,
                [.. papersOf[item.Id]],
                [.. starts[item.Id]]);
        });
    }

    // How many files are attached to each of the records.
    private Task<Dictionary<Guid, int>> FilesAsync(EntityKind kind, List<Guid> ownerIds, CancellationToken cancellationToken) =>
        dbContext.Set<Document>().AsNoTracking()
            .Where(document => document.Owner.Kind == kind && ownerIds.Contains(document.Owner.Id) && !document.IsDeleted)
            .GroupBy(document => document.Owner.Id)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);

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
