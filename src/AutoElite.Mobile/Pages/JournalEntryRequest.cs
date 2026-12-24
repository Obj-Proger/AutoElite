namespace AutoElite.Mobile.Pages;

/// <summary>What the page of a new entry of a journal needs to know.</summary>
/// <param name="VehicleId">The car.</param>
/// <param name="VehicleName">The name of the car.</param>
/// <param name="OdometerKm">The mileage of the car, if known.</param>
public sealed record JournalEntryRequest(Guid VehicleId, string VehicleName, int? OdometerKm);
