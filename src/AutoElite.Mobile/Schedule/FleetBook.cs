using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The cars of the school with their papers, services and journals, read from the API or, without a network, from the
/// device. The mileage and the entries of the journal go through the queue of actions.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class FleetBook(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the cars in work.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The cars the user may see.</returns>
    public Task<Cached<IReadOnlyList<FleetVehicleItem>>> ReadAsync(CancellationToken cancellationToken) =>
        cache.GetListAsync(
            "vehicles/fleet",
            token => createApi().Api.V1.Vehicles.Fleet.GetAsync(request => request.QueryParameters.IsActive = true, token),
            FleetVehicleItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads everything about a car: its papers, services, repair and journal.</summary>
    /// <param name="vehicleId">The car.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The card of the car.</returns>
    public Task<Cached<VehicleCard>> ReadCardAsync(Guid vehicleId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"vehicles/{vehicleId:N}/card"),
            token => createApi().Api.V1.Vehicles[vehicleId].Card.GetAsync(cancellationToken: token),
            VehicleCard.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the kinds of work an entry of a journal can name.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The kinds of work the school offers.</returns>
    public Task<Cached<IReadOnlyList<ListItemOption>>> ReadWorksAsync(CancellationToken cancellationToken) =>
        cache.GetListAsync(
            $"lists/{SchoolList.VehicleWorks}",
            token => createApi().Api.V1.Lists[nameof(SchoolList.VehicleWorks)].OptionsPath.GetAsync(cancellationToken: token),
            ListItemOption.CreateFromDiscriminatorValue,
            cancellationToken);
}
