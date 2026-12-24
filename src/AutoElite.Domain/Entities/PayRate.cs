using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>What a staff member is paid from a day on, until a later rate takes its place.</summary>
/// <remarks>Checking that the month of the first day is not closed is up to the caller.</remarks>
public sealed class PayRate : AuditableEntity
{
    /// <summary>Gets the identifier of the staff member.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the first day the terms are in force.</summary>
    public DateOnly StartsOn { get; private set; }

    /// <summary>Gets the rate of an hour of driving, if such work is paid.</summary>
    public decimal? DrivingHour { get; private set; }

    /// <summary>Gets the rate of an academic hour of theory, if such work is paid.</summary>
    public decimal? TheoryHour { get; private set; }

    /// <summary>Gets the rate of an hour of an internal exam, if such work is paid.</summary>
    public decimal? ExamHour { get; private set; }

    /// <summary>Gets the share of the driving rate paid for a late cancellation or a no-show, in percent.</summary>
    public int BurntPercent { get; private set; }

    /// <summary>Gets the fixed part of a month, if there is one.</summary>
    public decimal? MonthlySalary { get; private set; }

    /// <summary>Gets the terms as one value.</summary>
    public PayTerms Terms => new(DrivingHour, TheoryHour, BurntPercent, MonthlySalary, ExamHour);

    private PayRate(Guid id, Guid userId, DateOnly startsOn) : base(id)
    {
        UserId = userId;
        StartsOn = startsOn;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PayRate()
    {
    }

    /// <summary>Sets what a staff member is paid from a day on.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="startsOn">The first day.</param>
    /// <param name="terms">The rates.</param>
    /// <returns>The rate, or the first validation failure encountered.</returns>
    public static Result<PayRate> Set(Guid userId, DateOnly startsOn, PayTerms terms)
    {
        var userResult = Guard.NotEmpty(userId, DomainErrors.Pay.UserIdEmpty);
        if (userResult.IsFailure)
            return Result.Failure<PayRate>(userResult.Error);

        var rate = new PayRate(Guid.CreateVersion7(), userId, startsOn);
        var changeResult = rate.Change(terms);

        return changeResult.IsSuccess ? rate : Result.Failure<PayRate>(changeResult.Error);
    }

    /// <summary>Changes the rates from the same day.</summary>
    /// <param name="terms">The new rates.</param>
    /// <returns>A failure if a rate is out of range.</returns>
    public Result Change(PayTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        if (!terms.AreValid())
            return Result.Failure(DomainErrors.Pay.RateOutOfRange);

        DrivingHour = terms.DrivingHour;
        TheoryHour = terms.TheoryHour;
        ExamHour = terms.ExamHour;
        BurntPercent = terms.BurntPercent;
        MonthlySalary = terms.MonthlySalary;

        return Result.Success();
    }
}
