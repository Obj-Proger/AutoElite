using AutoElite.Application.DrivingSlots;

namespace AutoElite.Application.Vehicles.DeactivateVehicle;

/// <summary>Deactivates the vehicle, closes its free windows and tells the office of the lessons to move.</summary>
internal sealed class DeactivateVehicleCommandHandler(IVehicleRepository vehicleRepository, WindowSync changes) : ICommandHandler<DeactivateVehicleCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeactivateVehicleCommand command, CancellationToken cancellationToken)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(command.VehicleId, cancellationToken);

        if (vehicle is null)
            return Result.Failure(ApplicationErrors.NotFound<Vehicle>());

        var result = vehicle.Deactivate();
        if (result.IsSuccess)
            await changes.ApplyAsync(vehicle, cancellationToken);

        return result;
    }
}
