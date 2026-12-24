using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;

namespace AutoElite.Client.Offline.Actions;

/// <summary>The instructor of a vehicle, or the administrator, writes down its mileage.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="OdometerKm">The reading of the odometer, in kilometres.</param>
public sealed record RecordVehicleOdometer(Guid VehicleId, int OdometerKm) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        return api.Api.V1.Vehicles[VehicleId].Odometer.PutAsync(
            new RecordVehicleOdometerCommand { VehicleId = VehicleId, OdometerKm = OdometerKm, IsCorrection = false },
            cancellationToken: cancellationToken);
    }
}
