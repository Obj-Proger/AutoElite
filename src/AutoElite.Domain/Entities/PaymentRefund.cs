using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// Money returned from a confirmed <see cref="Payment"/>: all of it or a part, in cash, by bank transfer, to the card
/// at the terminal, or online through the payment service the payment came from.
/// </summary>
/// <remarks>
/// <para>
/// A refund made at the office is completed as soon as it is recorded. An online refund is sent to the payment
/// service first: the amount is set aside on the payment while it is <see cref="RefundStatus.Pending"/>, and is taken
/// off the contract only when the service reports that the money was returned.
/// </para>
/// <para>
/// The caller saves the refund, the payment and the contract in one unit of work.
/// </para>
/// </remarks>
public sealed class PaymentRefund : AuditableEntity
{
    /// <summary>Gets the identifier of the payment the money comes back from.</summary>
    public Guid PaymentId { get; private set; }

    /// <summary>Gets the identifier of the contract of the payment.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the identifier of the student, copied from the payment.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the amount returned, in the payment currency.</summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>Gets how the money is returned; <see cref="PaymentMethod.Online"/> goes through the payment service.</summary>
    public PaymentMethod Method { get; private set; }

    /// <summary>Gets why the money is returned.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Gets the status of the refund.</summary>
    public RefundStatus Status { get; private set; }

    /// <summary>Gets the identifier of the refund in the payment service or the bank, if any.</summary>
    public string? ExternalReference { get; private set; }

    /// <summary>Gets why the payment service refused, for a failed refund.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>Gets the identifier of the staff member who made the refund.</summary>
    public Guid RequestedByUserId { get; private set; }

    /// <summary>Gets the UTC time the refund was made or sent to the payment service.</summary>
    public DateTime RequestedAtUtc { get; private set; }

    /// <summary>Gets the UTC time the money was returned, if it was.</summary>
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>Gets the UTC time the payment service refused, if it did.</summary>
    public DateTime? FailedAtUtc { get; private set; }

    private PaymentRefund(
        Guid id, Payment payment, Money amount, PaymentMethod method, string reason, Guid requestedByUserId, DateTime utcNow)
        : base(id)
    {
        PaymentId = payment.Id;
        ContractId = payment.ContractId;
        StudentId = payment.StudentId;
        Amount = amount;
        Method = method;
        Reason = reason;
        RequestedByUserId = requestedByUserId;
        RequestedAtUtc = utcNow;
        Status = RefundStatus.Pending;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PaymentRefund()
    {
    }

    /// <summary>
    /// Records money returned at the office, or by a bank transfer, and takes it off the payment and the contract at once.
    /// </summary>
    /// <param name="payment">The confirmed payment the money comes back from.</param>
    /// <param name="contract">The contract of the payment.</param>
    /// <param name="amount">The amount; positive, at most what can still be returned from the payment.</param>
    /// <param name="method">How the money was returned; any method but <see cref="PaymentMethod.Online"/>.</param>
    /// <param name="reason">Why the money is returned. Required.</param>
    /// <param name="externalReference">The number of the bank transfer or the receipt, if any.</param>
    /// <param name="requestedByUserId">The staff member returning the money.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The completed refund, or the first failure encountered.</returns>
    public static Result<PaymentRefund> Record(
        Payment payment,
        Contract contract,
        Money amount,
        PaymentMethod method,
        string? reason,
        string? externalReference,
        Guid requestedByUserId,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(payment);
        ArgumentNullException.ThrowIfNull(contract);

        if (method == PaymentMethod.Online)
            return Result.Failure<PaymentRefund>(DomainErrors.PaymentRefund.OnlineNeedsService);

        var refundResult = Validate(payment, method, reason, externalReference, requestedByUserId);
        if (refundResult.IsFailure)
            return Result.Failure<PaymentRefund>(refundResult.Error);

        var refund = new PaymentRefund(Guid.CreateVersion7(), payment, amount, method, refundResult.Value.Reason, requestedByUserId, utcNow)
        {
            ExternalReference = refundResult.Value.Reference
        };

        var completeResult = payment.CompleteRefund(contract, amount, wasReserved: false, utcNow);
        if (completeResult.IsFailure)
            return Result.Failure<PaymentRefund>(completeResult.Error);

        refund.Status = RefundStatus.Completed;
        refund.CompletedAtUtc = utcNow;

        return refund;
    }

    /// <summary>
    /// Starts a refund of an online payment through the payment service it came from and sets the amount aside on the
    /// payment until the service reports back.
    /// </summary>
    /// <param name="payment">The confirmed online payment the money comes back from.</param>
    /// <param name="amount">The amount; positive, at most what can still be returned from the payment.</param>
    /// <param name="reason">Why the money is returned. Required.</param>
    /// <param name="requestedByUserId">The staff member returning the money.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The pending refund, or the first failure encountered.</returns>
    public static Result<PaymentRefund> Request(
        Payment payment, Money amount, string? reason, Guid requestedByUserId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(payment);

        if (payment.Method != PaymentMethod.Online || payment.Provider is null)
            return Result.Failure<PaymentRefund>(DomainErrors.PaymentRefund.PaymentNotOnline);

        var refundResult = Validate(payment, PaymentMethod.Online, reason, externalReference: null, requestedByUserId);
        if (refundResult.IsFailure)
            return Result.Failure<PaymentRefund>(refundResult.Error);

        var reserveResult = payment.ReserveRefund(amount);
        if (reserveResult.IsFailure)
            return Result.Failure<PaymentRefund>(reserveResult.Error);

        return new PaymentRefund(
            Guid.CreateVersion7(), payment, amount, PaymentMethod.Online, refundResult.Value.Reason, requestedByUserId, utcNow);
    }

    /// <summary>Records the identifier the payment service gave the refund.</summary>
    /// <returns>A failure if the refund is not pending, or the reference is empty or too long.</returns>
    public Result SetExternalReference(string? externalReference)
    {
        if (Status != RefundStatus.Pending)
            return Result.Failure(DomainErrors.PaymentRefund.NotPending);

        var referenceResult = Guard.RequiredText(
            externalReference, Payment.MaxExternalReferenceLength, DomainErrors.Payment.ExternalReferenceEmpty,
            DomainErrors.Payment.ExternalReferenceTooLong);
        if (referenceResult.IsFailure)
            return Result.Failure(referenceResult.Error);

        ExternalReference = referenceResult.Value;

        return Result.Success();
    }

    /// <summary>Records that the payment service returned the money and takes it off the payment and the contract.</summary>
    /// <param name="payment">The payment of this refund.</param>
    /// <param name="contract">The contract of the payment.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the refund is not pending or the payment is a different one.</returns>
    public Result Complete(Payment payment, Contract contract, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(payment);
        ArgumentNullException.ThrowIfNull(contract);

        if (Status != RefundStatus.Pending)
            return Result.Failure(DomainErrors.PaymentRefund.NotPending);

        if (payment.Id != PaymentId)
            return Result.Failure(DomainErrors.PaymentRefund.PaymentMismatch);

        var completeResult = payment.CompleteRefund(contract, Amount, wasReserved: true, utcNow);
        if (completeResult.IsFailure)
            return completeResult;

        Status = RefundStatus.Completed;
        CompletedAtUtc = utcNow;

        return Result.Success();
    }

    /// <summary>Records that the payment service refused to return the money and gives the amount back to the payment.</summary>
    /// <param name="payment">The payment of this refund.</param>
    /// <param name="failureReason">What the payment service said, if anything.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the refund is not pending or the payment is a different one.</returns>
    public Result Fail(Payment payment, string? failureReason, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(payment);

        if (Status != RefundStatus.Pending)
            return Result.Failure(DomainErrors.PaymentRefund.NotPending);

        if (payment.Id != PaymentId)
            return Result.Failure(DomainErrors.PaymentRefund.PaymentMismatch);

        payment.ReleaseRefund(Amount);
        Status = RefundStatus.Failed;
        FailedAtUtc = utcNow;
        FailureReason = string.IsNullOrWhiteSpace(failureReason)
            ? null
            : failureReason.Trim()[..Math.Min(failureReason.Trim().Length, Payment.MaxReasonLength)];

        return Result.Success();
    }

    private static Result<(string Reason, string? Reference)> Validate(
        Payment payment, PaymentMethod method, string? reason, string? externalReference, Guid requestedByUserId)
    {
        var methodResult = Guard.DefinedEnum(method, DomainErrors.Payment.MethodNotDefined);
        if (methodResult.IsFailure)
            return Result.Failure<(string, string?)>(methodResult.Error);

        if (payment.Status != PaymentStatus.Confirmed)
            return Result.Failure<(string, string?)>(DomainErrors.Payment.NotConfirmed);

        if (requestedByUserId == Guid.Empty)
            return Result.Failure<(string, string?)>(DomainErrors.Payment.UserIdEmpty);

        var reasonResult = Guard.RequiredText(reason, Payment.MaxReasonLength, DomainErrors.Payment.ReasonEmpty, DomainErrors.Payment.ReasonTooLong);
        if (reasonResult.IsFailure)
            return Result.Failure<(string, string?)>(reasonResult.Error);

        var referenceResult = Guard.OptionalText(externalReference, Payment.MaxExternalReferenceLength, DomainErrors.Payment.ExternalReferenceTooLong);
        if (referenceResult.IsFailure)
            return Result.Failure<(string, string?)>(referenceResult.Error);

        return (reasonResult.Value, referenceResult.Value);
    }
}
