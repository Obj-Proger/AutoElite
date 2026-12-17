namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// A part of a payment schedule template: the share of the contract price to pay, and when, counted from the start of
/// the contract in months and days.
/// </summary>
public sealed class SchedulePart : ValueObject
{
    /// <summary>The longest offset in months.</summary>
    public const int MaxOffsetMonths = 60;

    /// <summary>The longest offset in days.</summary>
    public const int MaxOffsetDays = 365;

    /// <summary>The decimals of a share.</summary>
    public const int ShareDecimals = 2;

    /// <summary>Gets the share of the price, in percent, greater than 0 and at most 100.</summary>
    public decimal SharePercent { get; }

    /// <summary>Gets how many months after the start the part is due.</summary>
    public int OffsetMonths { get; }

    /// <summary>Gets how many days after the start, on top of the months, the part is due.</summary>
    public int OffsetDays { get; }

    private SchedulePart(decimal sharePercent, int offsetMonths, int offsetDays)
    {
        SharePercent = sharePercent;
        OffsetMonths = offsetMonths;
        OffsetDays = offsetDays;
    }

    /// <summary>Validates and creates a part.</summary>
    /// <param name="sharePercent">The share, greater than 0 and at most 100, with at most two decimals.</param>
    /// <param name="offsetMonths">The months after the start, from 0 to <see cref="MaxOffsetMonths"/>.</param>
    /// <param name="offsetDays">The days after the start on top of the months, from 0 to <see cref="MaxOffsetDays"/>.</param>
    /// <returns>The part, or a failure if a value is out of range.</returns>
    public static Result<SchedulePart> Create(decimal sharePercent, int offsetMonths, int offsetDays)
    {
        if (sharePercent <= 0m || sharePercent > 100m || decimal.Round(sharePercent, ShareDecimals) != sharePercent)
            return Result.Failure<SchedulePart>(DomainErrors.PaymentScheduleTemplate.ShareOutOfRange);

        if (offsetMonths is < 0 or > MaxOffsetMonths || offsetDays is < 0 or > MaxOffsetDays)
            return Result.Failure<SchedulePart>(DomainErrors.PaymentScheduleTemplate.OffsetOutOfRange);

        return new SchedulePart(sharePercent, offsetMonths, offsetDays);
    }

    /// <summary>Gets the day the part is due for a contract that starts on a day.</summary>
    /// <param name="start">The first day of the contract.</param>
    public DateOnly DueFrom(DateOnly start) => start.AddMonths(OffsetMonths).AddDays(OffsetDays);

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return SharePercent;
        yield return OffsetMonths;
        yield return OffsetDays;
    }
}
