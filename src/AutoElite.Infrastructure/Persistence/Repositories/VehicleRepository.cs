using AutoElite.Application.Vehicles;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads vehicles with their planned services, and adds them.</summary>
internal sealed class VehicleRepository(AutoEliteDbContext dbContext) : Repository<Vehicle>(dbContext), IVehicleRepository
{
    /// <inheritdoc />
    public override Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        WithMaintenance().FirstOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Vehicle>> GetInServiceAsync(CancellationToken cancellationToken = default) =>
        await WithMaintenance().Where(vehicle => vehicle.IsActive).OrderBy(vehicle => vehicle.Id).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> PlateExistsAsync(
        LicensePlate plate, Guid? exceptVehicleId = null, CancellationToken cancellationToken = default) =>
        Aggregates.AnyAsync(vehicle => vehicle.Plate == plate && vehicle.Id != exceptVehicleId, cancellationToken);

    private IQueryable<Vehicle> WithMaintenance() => Aggregates.Include(vehicle => vehicle.MaintenanceRules);
}

/// <summary>Loads, adds and removes the papers of vehicles.</summary>
internal sealed class VehiclePaperRepository(AutoEliteDbContext dbContext)
    : Repository<VehiclePaper>(dbContext), IVehiclePaperRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<VehiclePaper>> GetOfKindAsync(
        Guid vehicleId, Guid kindId, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(paper => paper.VehicleId == vehicleId && paper.KindId == kindId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<VehiclePaper>> GetEndingAsync(
        DateOnly today, DateOnly endsBy, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(paper => paper.ValidUntil >= today && paper.ValidUntil <= endsBy
                && !Aggregates.Any(later => later.VehicleId == paper.VehicleId
                    && later.KindId == paper.KindId
                    && later.Id != paper.Id
                    && (later.ValidUntil == null || later.ValidUntil > paper.ValidUntil)))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(VehiclePaper paper) => Aggregates.Remove(paper);
}

/// <summary>Loads, adds and removes the entries of the journals of vehicles.</summary>
internal sealed class VehicleEventRepository(AutoEliteDbContext dbContext)
    : Repository<VehicleEvent>(dbContext), IVehicleEventRepository
{
    /// <inheritdoc />
    public void Remove(VehicleEvent entry) => Aggregates.Remove(entry);
}

/// <summary>Loads and adds places.</summary>
internal sealed class PlaceRepository(AutoEliteDbContext dbContext) : Repository<Place>(dbContext);
