namespace AutoElite.Application.Vehicles;

/// <summary>Why a vehicle cannot be used for a lesson.</summary>
public enum VehicleObstacle
{
    /// <summary>It is taken out of service.</summary>
    OutOfService = 1,

    /// <summary>It is in repair on the day.</summary>
    InRepair = 2,

    /// <summary>Its insurance ends before the day, and the school opens no windows without one.</summary>
    InsuranceExpired = 3
}
