using AutoElite.Application.Vehicles;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeVehicleRepository : InMemoryRepository<Vehicle>, IVehicleRepository
{
    public Task<bool> PlateExistsAsync(LicensePlate plate, Guid? exceptVehicleId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(vehicle => vehicle.Id != exceptVehicleId && vehicle.Plate == plate));

    public Task<IReadOnlyList<Vehicle>> GetInServiceAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Vehicle>>([.. Items.Where(vehicle => vehicle.IsActive)]);
}

/// <summary>The papers of vehicles kept in memory.</summary>
internal sealed class FakeVehiclePaperRepository : InMemoryRepository<VehiclePaper>, IVehiclePaperRepository
{
    public Task<IReadOnlyList<VehiclePaper>> GetOfKindAsync(
        Guid vehicleId, Guid kindId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<VehiclePaper>>(
            [.. Items.Where(paper => paper.VehicleId == vehicleId && paper.KindId == kindId)]);

    public Task<IReadOnlyList<VehiclePaper>> GetEndingAsync(
        DateOnly today, DateOnly endsBy, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<VehiclePaper>>(
            [.. Items.Where(paper => paper.ValidUntil >= today && paper.ValidUntil <= endsBy)]);
}

/// <summary>The journals of vehicles kept in memory.</summary>
internal sealed class FakeVehicleEventRepository : InMemoryRepository<VehicleEvent>, IVehicleEventRepository;
