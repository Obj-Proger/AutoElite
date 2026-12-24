using AutoElite.Application.Vehicles;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds vehicles.</summary>
internal sealed class VehicleRepository(AutoEliteDbContext dbContext) : Repository<Vehicle>(dbContext), IVehicleRepository
{
    /// <inheritdoc />
    public Task<bool> PlateExistsAsync(
        LicensePlate plate, Guid? exceptVehicleId = null, CancellationToken cancellationToken = default) =>
        Aggregates.AnyAsync(vehicle => vehicle.Plate == plate && vehicle.Id != exceptVehicleId, cancellationToken);
}

/// <summary>Loads and adds places.</summary>
internal sealed class PlaceRepository(AutoEliteDbContext dbContext) : Repository<Place>(dbContext);
