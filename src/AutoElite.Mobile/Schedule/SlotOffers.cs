using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The practice slots a driving instructor offers: a new slot with a vehicle and, if wanted, a place, and a slot
/// withdrawn with a reason. These need the network, since the API checks that the instructor and the vehicle are free
/// at that time; the vehicles and places to choose from are read from the API or, without a network, from the device.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class SlotOffers(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the vehicles in service the instructor can offer slots with.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The vehicles.</returns>
    public Task<Cached<IReadOnlyList<VehicleItem>>> ReadVehiclesAsync(CancellationToken cancellationToken) =>
        cache.GetListAsync(
            "vehicles/active",
            token => createApi().Api.V1.Vehicles.GetAsync(request => request.QueryParameters.IsActive = true, token),
            VehicleItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the places in use where a lesson can start.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The places.</returns>
    public Task<Cached<IReadOnlyList<PlaceItem>>> ReadPlacesAsync(CancellationToken cancellationToken) =>
        cache.GetListAsync(
            "places/active",
            token => createApi().Api.V1.Places.GetAsync(request => request.QueryParameters.IsActive = true, token),
            PlaceItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Offers a slot that students whose contract matches the vehicle can book.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="start">The start, in the future.</param>
    /// <param name="end">The end; a slot lasts at most 4 hours.</param>
    /// <param name="placeId">The place where the lesson starts, or <see langword="null"/>.</param>
    /// <param name="placeText">Another place in words, when it is not in the list, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the slot is offered.</returns>
    public Task OfferAsync(
        Guid vehicleId,
        DateTimeOffset start,
        DateTimeOffset end,
        Guid? placeId,
        string? placeText,
        CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots.PostAsync(
            new OfferDrivingSlotCommand
            {
                VehicleId = vehicleId,
                StartUtc = start.ToUniversalTime(),
                EndUtc = end.ToUniversalTime(),
                PlaceId = placeId,
                PlaceText = placeText
            },
            cancellationToken: cancellationToken);

    /// <summary>Withdraws a slot; its booking, if any, is cancelled and the student is told why.</summary>
    /// <param name="slotId">The slot.</param>
    /// <param name="reason">Why the slot is withdrawn.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the slot is withdrawn.</returns>
    public Task WithdrawAsync(Guid slotId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].Withdraw.PostAsync(
            new WithdrawDrivingSlotCommand { SlotId = slotId, Reason = reason }, cancellationToken: cancellationToken);
}
