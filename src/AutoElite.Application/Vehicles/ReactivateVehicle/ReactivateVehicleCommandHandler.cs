using AutoElite.Application.DrivingSlots;

namespace AutoElite.Application.Vehicles.ReactivateVehicle;

/// <summary>Reactivates the vehicle and opens the windows closed when it was taken out of service.</summary>
internal sealed class ReactivateVehicleCommandHandler(IVehicleRepository vehicleRepository, WindowSync changes) : ICommandHandler<ReactivateVehicleCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ReactivateVehicleCommand command, CancellationToken cancellationToken)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(command.VehicleId, cancellationToken);

        if (vehicle is null)
            return Result.Failure(ApplicationErrors.NotFound<Vehicle>());

        var result = vehicle.Reactivate();
        if (result.IsSuccess)
            await changes.ApplyAsync(vehicle, cancellationToken);

        return result;
    }
}
