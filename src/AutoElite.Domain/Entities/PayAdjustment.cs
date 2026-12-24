using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>An addition to the pay of a staff member for a month, or a deduction from it, with its reason.</summary>
/// <remarks>Checking that the month is not closed is up to the caller.</remarks>
public sealed class PayAdjustment : AuditableEntity
{
    /// <summary>The longest reason.</summary>
    public const int MaxReasonLength = 200;

    /// <summary>Gets the identifier of the staff member.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the month, by its first day.</summary>
    public DateOnly Month { get; private set; }

    /// <summary>Gets the amount; a deduction is below zero.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Gets the reason.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Gets who entered it.</summary>
    public Guid EnteredByUserId { get; private set; }

    private PayAdjustment(Guid id, Guid userId, DateOnly month, decimal amount, string reason, Guid enteredByUserId) : base(id)
    {
        UserId = userId;
        Month = month;
        Amount = amount;
        Reason = reason;
        EnteredByUserId = enteredByUserId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PayAdjustment()
    {
    }

    /// <summary>Enters an adjustment.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="month">Any day of the month.</param>
    /// <param name="amount">The amount; a deduction is below zero.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="enteredByUserId">Who enters it.</param>
    /// <returns>The adjustment, or the first validation failure encountered.</returns>
    public static Result<PayAdjustment> Enter(Guid userId, DateOnly month, decimal amount, string reason, Guid enteredByUserId)
    {
        var userResult = Guard.NotEmpty(userId, DomainErrors.Pay.UserIdEmpty);
        if (userResult.IsFailure)
            return Result.Failure<PayAdjustment>(userResult.Error);

        if (amount == 0 || Math.Abs(amount) > PayTerms.MaxAmount || decimal.Round(amount, 2) != amount)
            return Result.Failure<PayAdjustment>(DomainErrors.Pay.AdjustmentOutOfRange);

        var reasonResult = Guard.RequiredText(
            reason, MaxReasonLength, DomainErrors.Pay.ReasonRequired, DomainErrors.Pay.ReasonTooLong);
        if (reasonResult.IsFailure)
            return Result.Failure<PayAdjustment>(reasonResult.Error);

        return new PayAdjustment(
            Guid.CreateVersion7(), userId, new DateOnly(month.Year, month.Month, 1), amount, reasonResult.Value, enteredByUserId);
    }
}
