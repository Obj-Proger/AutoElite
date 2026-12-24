namespace AutoElite.Domain.Enums;

/// <summary>What happened to a vehicle, as its journal records it.</summary>
public enum VehicleEventKind
{
    /// <summary>A planned service.</summary>
    Maintenance = 1,

    /// <summary>A repair.</summary>
    Repair = 2,

    /// <summary>A road accident.</summary>
    Accident = 3,

    /// <summary>A change of the tyres.</summary>
    Tyres = 4,

    /// <summary>Anything else.</summary>
    Other = 5
}
