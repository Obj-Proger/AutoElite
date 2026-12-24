using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Returns seeded vehicles and records the list arguments; filtering is the infrastructure's job.</summary>
internal sealed class FakeVehicleQueries : IVehicleQueries
{
    private readonly Dictionary<Guid, VehicleItem> _vehicles = [];

    public (VehicleListFilter Filter, DataScope Scope)? LastListCall { get; private set; }

    public void Seed(VehicleItem vehicle) => _vehicles.Add(vehicle.Id, vehicle);

    public Task<IReadOnlyList<VehicleItem>> GetListAsync(
        VehicleListFilter filter, DataScope scope, CancellationToken cancellationToken = default)
    {
        LastListCall = (filter, scope);

        return Task.FromResult<IReadOnlyList<VehicleItem>>([.. _vehicles.Values]);
    }

    public Task<VehicleItem?> GetAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_vehicles.GetValueOrDefault(vehicleId));

    /// <summary>Gets the rows of the fleet; add to it what the page is to show.</summary>
    public List<FleetRow> Fleet { get; } = [];

    /// <summary>Gets the entries of the journals.</summary>
    public List<VehicleEventRow> Journal { get; } = [];

    public Task<IReadOnlyList<FleetRow>> GetFleetAsync(
        VehicleListFilter filter, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        LastListCall = (filter, scope);

        return Task.FromResult<IReadOnlyList<FleetRow>>([.. Fleet]);
    }

    public Task<FleetRow?> GetFleetVehicleAsync(Guid vehicleId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult(Fleet.SingleOrDefault(row => row.Vehicle.Id == vehicleId));

    public Task<IReadOnlyList<VehicleEventRow>> GetJournalAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<VehicleEventRow>>([.. Journal.Where(row => row.Entry.VehicleId == vehicleId)]);
}
