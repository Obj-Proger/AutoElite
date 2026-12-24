using AutoElite.Domain.Entities;

namespace AutoElite.Domain.ValueObjects;

/// <summary>How often a service is needed: by the distance, by the time, or by both, whichever comes first.</summary>
/// <param name="EveryKm">How many kilometres pass between two services, if the distance counts.</param>
/// <param name="EveryMonths">How many months pass between two services, if the time counts.</param>
public sealed record MaintenanceInterval(int? EveryKm, int? EveryMonths)
{
    /// <summary>Tells whether at least one of the two counts and both are within their ranges.</summary>
    /// <returns><see langword="true"/> if the interval may be kept.</returns>
    public bool IsValid() =>
        (EveryKm is not null || EveryMonths is not null)
        && EveryKm is null or (>= MaintenanceRule.MinEveryKm and <= MaintenanceRule.MaxEveryKm)
        && EveryMonths is null or (>= 1 and <= MaintenanceRule.MaxEveryMonths);
}
