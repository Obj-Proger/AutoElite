using AutoElite.Application.Settings;

namespace AutoElite.Application.Vehicles;

/// <summary>
/// Decides what the caller may do with a vehicle: administrators manage the fleet, managers and driving instructors see the
/// vehicles of their branches, and the instructor who looks after a vehicle keeps its journal if the school lets them.
/// </summary>
internal sealed class VehicleAccess(
    IVehicleRepository vehicleRepository, SchoolSettingsProvider settingsProvider, ICurrentUser currentUser)
{
    /// <summary>Gets whether the caller manages the fleet.</summary>
    public bool MayManage => currentUser.IsInRole(UserRole.Administrator);

    /// <summary>Loads a vehicle the caller may see.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<Vehicle>> LoadAsync(Guid vehicleId, CancellationToken cancellationToken)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken);

        return vehicle is not null && DataScope.For(currentUser).Includes(vehicle.BranchId)
            ? vehicle
            : Result.Failure<Vehicle>(ApplicationErrors.NotFound<Vehicle>());
    }

    /// <summary>Loads a vehicle whose journal and mileage the caller may keep.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<Vehicle>> LoadForJournalAsync(Guid vehicleId, CancellationToken cancellationToken)
    {
        var result = await LoadAsync(vehicleId, cancellationToken);
        if (result.IsFailure || await MayWriteJournalAsync(result.Value, cancellationToken))
            return result;

        return Result.Failure<Vehicle>(ApplicationErrors.Auth.Forbidden);
    }

    /// <summary>Determines whether the caller may keep the journal and the mileage of a vehicle.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<bool> MayWriteJournalAsync(Vehicle vehicle, CancellationToken cancellationToken) =>
        MayManage
        || (vehicle.InstructorId is { } instructorId
            && instructorId == currentUser.UserId
            && (await settingsProvider.GetAsync(cancellationToken)).InstructorsKeepJournal);
}
