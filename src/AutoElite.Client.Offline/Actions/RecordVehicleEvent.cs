using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Client.Offline.Actions;

/// <summary>
/// The instructor of a vehicle, or the administrator, adds an entry to its journal. The entry carries the identifier the
/// device chose, so that sending it again after an answer was lost records it once.
/// </summary>
/// <param name="EventId">The identifier of the entry, chosen on the device.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="EventKind">What happened.</param>
/// <param name="HappenedOn">The day it happened.</param>
/// <param name="WorkId">The kind of work, needed for a service.</param>
/// <param name="OdometerKm">The mileage then, if noted.</param>
/// <param name="Cost">What it cost in the currency of the school, with at most two decimals, if known.</param>
/// <param name="Comment">The details, if given.</param>
public sealed record RecordVehicleEvent(
    Guid EventId,
    Guid VehicleId,
    VehicleEventKind EventKind,
    DateOnly HappenedOn,
    Guid? WorkId = null,
    int? OdometerKm = null,
    decimal? Cost = null,
    string? Comment = null) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        // The OpenAPI document describes decimals as doubles; two decimals of money survive the conversion.
        return api.Api.V1.Vehicles[VehicleId].Events.PostAsync(
            new VehicleEventInput
            {
                EventId = EventId,
                Kind = EventKind,
                WorkId = WorkId,
                HappenedOn = new Date(HappenedOn.Year, HappenedOn.Month, HappenedOn.Day),
                OdometerKm = OdometerKm,
                Cost = (double?)Cost,
                Comment = Comment
            },
            cancellationToken: cancellationToken);
    }
}
