using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>What an entry of the journal of a vehicle says.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="WorkId">The kind of work, for a service or a repair, if chosen.</param>
/// <param name="HappenedOn">The day it happened.</param>
/// <param name="OdometerKm">The mileage then, if written down.</param>
/// <param name="Cost">What it cost, if known.</param>
/// <param name="Comment">The details, if given.</param>
public sealed record VehicleEventContent(
    VehicleEventKind Kind, Guid? WorkId, DateOnly HappenedOn, int? OdometerKm, Money? Cost, string? Comment);
