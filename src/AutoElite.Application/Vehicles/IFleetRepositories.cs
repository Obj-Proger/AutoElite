namespace AutoElite.Application.Vehicles;

/// <summary>Loads, adds and removes the papers of vehicles.</summary>
public interface IVehiclePaperRepository : IRepository<VehiclePaper>
{
    /// <summary>Loads the papers of a kind that a vehicle has or had.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="kindId">The kind.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<VehiclePaper>> GetOfKindAsync(Guid vehicleId, Guid kindId, CancellationToken cancellationToken = default);

    /// <summary>Loads the papers of the vehicles in service that end by a day, except those a later paper replaces.</summary>
    /// <param name="today">The current day; papers that have ended are left out.</param>
    /// <param name="endsBy">The last day to look at.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<VehiclePaper>> GetEndingAsync(DateOnly today, DateOnly endsBy, CancellationToken cancellationToken = default);

    /// <summary>Removes a paper; it is deleted on the next save.</summary>
    /// <param name="paper">The paper.</param>
    void Remove(VehiclePaper paper);
}

/// <summary>Loads, adds and removes the entries of the journals of vehicles.</summary>
public interface IVehicleEventRepository : IRepository<VehicleEvent>
{
    /// <summary>Removes an entry; it is deleted on the next save.</summary>
    /// <param name="entry">The entry.</param>
    void Remove(VehicleEvent entry);
}
