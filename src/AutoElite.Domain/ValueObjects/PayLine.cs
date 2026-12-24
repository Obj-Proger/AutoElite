using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>A line of the pay of a staff member for a month.</summary>
/// <param name="Kind">What the line is for.</param>
/// <param name="Hours">The hours, for lessons.</param>
/// <param name="Rate">The rate of an hour, or the salary of a whole month; empty when no rate is set for such work.</param>
/// <param name="Amount">The amount; a deduction is below zero.</param>
/// <param name="ForMonth">The closed month a correction is for, by its first day.</param>
/// <param name="Note">The reason of an adjustment.</param>
public sealed record PayLine(PayLineKind Kind, decimal? Hours, decimal? Rate, decimal Amount, DateOnly? ForMonth, string? Note)
{
    /// <summary>Gets a value indicating whether the line comes from the work and the rates of the month itself.</summary>
    public bool IsForWork => Kind is not (PayLineKind.Adjustment or PayLineKind.Correction);
}

/// <summary>Work of a staff member that is counted for the pay.</summary>
/// <param name="Kind">The kind of the work: driving, theory or burnt hours.</param>
/// <param name="Day">The day, in the time zone of the school.</param>
/// <param name="Hours">The hours; academic ones for theory.</param>
public sealed record PaidWork(PayLineKind Kind, DateOnly Day, decimal Hours);
