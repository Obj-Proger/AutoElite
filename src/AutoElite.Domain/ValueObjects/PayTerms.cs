namespace AutoElite.Domain.ValueObjects;

/// <summary>What a staff member is paid, in the currency of the school; an empty rate means that such work is not paid.</summary>
/// <param name="DrivingHour">The rate of an hour of driving.</param>
/// <param name="TheoryHour">The rate of an academic hour of theory.</param>
/// <param name="BurntPercent">The share of the driving rate paid for a late cancellation or a no-show, in percent.</param>
/// <param name="MonthlySalary">The fixed part of a month.</param>
/// <param name="ExamHour">The rate of an hour of an internal exam.</param>
public sealed record PayTerms(
    decimal? DrivingHour, decimal? TheoryHour, int BurntPercent, decimal? MonthlySalary, decimal? ExamHour = null)
{
    /// <summary>The largest rate and salary.</summary>
    public const decimal MaxAmount = 10_000_000m;

    /// <summary>The share that is offered for a late cancellation or a no-show.</summary>
    public const int DefaultBurntPercent = 50;

    /// <summary>Tells whether every rate is within its range and has at most two decimals.</summary>
    /// <returns><see langword="true"/> if the terms may be kept.</returns>
    public bool AreValid() =>
        BurntPercent is >= 0 and <= 100
        && IsValid(DrivingHour) && IsValid(TheoryHour) && IsValid(MonthlySalary) && IsValid(ExamHour);

    private static bool IsValid(decimal? amount) =>
        amount is not { } value || (value is >= 0 and <= MaxAmount && decimal.Round(value, 2) == value);
}
