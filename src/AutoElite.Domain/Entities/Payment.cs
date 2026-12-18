using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A payment towards a <see cref="Contract"/>, recorded by a manager or made online by the student.
/// </summary>
/// <remarks>
/// <para>
/// Confirming a payment adds it to the contract's paid amount and refunding takes it off, in the same call, so the
/// two can never disagree. The caller saves both aggregates in one unit of work.
/// </para>
/// <para>
/// Payments are never deleted: a payment recorded by mistake, or an online payment that failed, is cancelled with a
/// reason. Money goes back through <see cref="PaymentRefund"/>, in one or more parts: the payment keeps what was
/// returned and what is on its way back, and becomes <see cref="PaymentStatus.Refunded"/> once all of it was returned.
/// </para>
/// </remarks>
public sealed class Payment : AuditableEntity
{
    /// <summary>The longest purpose.</summary>
    public const int MaxPurposeLength = 500;

    /// <summary>The longest external reference.</summary>
    public const int MaxExternalReferenceLength = 200;

    /// <summary>The longest reason of a refund or a cancellation.</summary>
    public const int MaxReasonLength = 1000;

    /// <summary>The longest number of the receipt given at the office.</summary>
    public const int MaxReceiptNumberLength = 100;

    /// <summary>Gets the identifier of the contract the payment is for.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the identifier of the student, copied from the contract for the student's payment history.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the amount, in the contract currency.</summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>Gets how the payment was made.</summary>
    public PaymentMethod Method { get; private set; }

    /// <summary>Gets what the payment is for, for example "Tuition, first instalment".</summary>
    public string Purpose { get; private set; } = null!;

    /// <summary>Gets the identifier of the payment in the gateway or bank, if any.</summary>
    public string? ExternalReference { get; private set; }

    /// <summary>
    /// Gets the identifier of the staff member who recorded the payment, or <see langword="null"/> for an online
    /// payment started by the student.
    /// </summary>
    public Guid? RegisteredByUserId { get; private set; }

    /// <summary>Gets the payment status.</summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>Gets the UTC time the payment was recorded.</summary>
    public DateTime RegisteredAtUtc { get; private set; }

    /// <summary>Gets the UTC time the payment was confirmed, if it was.</summary>
    public DateTime? ConfirmedAtUtc { get; private set; }

    /// <summary>Gets the UTC time the payment was refunded, if it was.</summary>
    public DateTime? RefundedAtUtc { get; private set; }

    /// <summary>Gets the UTC time the payment was cancelled, if it was.</summary>
    public DateTime? CancelledAtUtc { get; private set; }

    /// <summary>Gets the reason for the cancellation, or for the refund made before refunds came in parts, if any.</summary>
    public string? Reason { get; private set; }

    /// <summary>Gets the payment service an online payment went through, or <see langword="null"/> for any other payment.</summary>
    public PaymentProvider? Provider { get; private set; }

    /// <summary>Gets the number of the receipt the office gave for the payment, if it was written down.</summary>
    public string? ReceiptNumber { get; private set; }

    /// <summary>Gets how much of the payment has been returned.</summary>
    public Money RefundedAmount { get; private set; } = null!;

    /// <summary>Gets how much of the payment is on its way back through the payment service.</summary>
    public Money PendingRefundAmount { get; private set; } = null!;

    /// <summary>
    /// Gets the UTC time the receipt of full settlement was sent for this online payment, once the contract was
    /// completed; <see langword="null"/> until then or when no such receipt is needed.
    /// </summary>
    public DateTime? SettlementReceiptSentAtUtc { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the payment service sent the customer a receipt of prepayment with this online
    /// payment, which a receipt of full settlement must follow once the training is provided.
    /// </summary>
    public bool ServiceSentReceipt { get; private set; }

    /// <summary>Gets how much of the payment can still be returned.</summary>
    public Money RefundableAmount => Status == PaymentStatus.Confirmed ? Amount - RefundedAmount - PendingRefundAmount : Money.Zero(Amount.Currency);

    private Payment(
        Guid id, Contract contract, Money amount, PaymentMethod method, string purpose, string? externalReference,
        Guid? registeredByUserId, DateTime utcNow)
        : base(id)
    {
        ContractId = contract.Id;
        StudentId = contract.StudentId;
        Amount = amount;
        Method = method;
        Purpose = purpose;
        ExternalReference = externalReference;
        RegisteredByUserId = registeredByUserId;
        RegisteredAtUtc = utcNow;
        Status = PaymentStatus.Registered;
        RefundedAmount = Money.Zero(amount.Currency);
        PendingRefundAmount = Money.Zero(amount.Currency);
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private Payment()
    {
    }

    /// <summary>Records a new payment with status <see cref="PaymentStatus.Registered"/>.</summary>
    /// <param name="contract">The contract the payment is for; payments are accepted for a contract in any status.</param>
    /// <param name="amount">The amount; must be positive and in the contract currency.</param>
    /// <param name="method">How the payment was made.</param>
    /// <param name="purpose">What the payment is for. Required.</param>
    /// <param name="externalReference">The identifier in the gateway or bank, if any.</param>
    /// <param name="registeredByUserId">The staff member recording the payment, or <see langword="null"/> for an online payment.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="receiptNumber">The number of the receipt the office gave, if it was written down.</param>
    /// <param name="id">
    /// The identifier the client chose, so that a payment it sends again is recognised; a new one when
    /// <see langword="null"/>.
    /// </param>
    /// <returns>The payment, or the first validation failure encountered.</returns>
    public static Result<Payment> Register(
        Contract contract,
        Money amount,
        PaymentMethod method,
        string? purpose,
        string? externalReference,
        Guid? registeredByUserId,
        DateTime utcNow,
        string? receiptNumber = null,
        Guid? id = null)
    {
        if (id == Guid.Empty)
            return Result.Failure<Payment>(DomainErrors.Payment.IdEmpty);

        if (!amount.HasSameCurrencyAs(contract.Price))
            return Result.Failure<Payment>(DomainErrors.Payment.CurrencyMismatch);

        if (!amount.IsPositive)
            return Result.Failure<Payment>(DomainErrors.Payment.AmountNotPositive);

        var methodResult = Guard.DefinedEnum(method, DomainErrors.Payment.MethodNotDefined);
        if (methodResult.IsFailure)
            return Result.Failure<Payment>(methodResult.Error);

        var purposeResult = Guard.RequiredText(purpose, MaxPurposeLength, DomainErrors.Payment.PurposeEmpty, DomainErrors.Payment.PurposeTooLong);
        if (purposeResult.IsFailure)
            return Result.Failure<Payment>(purposeResult.Error);

        var referenceResult = Guard.OptionalText(externalReference, MaxExternalReferenceLength, DomainErrors.Payment.ExternalReferenceTooLong);
        if (referenceResult.IsFailure)
            return Result.Failure<Payment>(referenceResult.Error);

        if (registeredByUserId is { } userId && userId == Guid.Empty)
            return Result.Failure<Payment>(DomainErrors.Payment.UserIdEmpty);

        var receiptResult = Guard.OptionalText(receiptNumber, MaxReceiptNumberLength, DomainErrors.Payment.ReceiptNumberTooLong);
        if (receiptResult.IsFailure)
            return Result.Failure<Payment>(receiptResult.Error);

        return new Payment(
            id ?? Guid.CreateVersion7(), contract, amount, method, purposeResult.Value, referenceResult.Value, registeredByUserId, utcNow)
        {
            ReceiptNumber = receiptResult.Value
        };
    }

    /// <summary>
    /// Confirms that the money was received, adds it to the contract's paid amount and raises
    /// <see cref="PaymentConfirmedDomainEvent"/>.
    /// </summary>
    /// <param name="contract">The contract of this payment.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the payment is not registered, the contract is a different one, or the contract rejects the amount.</returns>
    public Result Confirm(Contract contract, DateTime utcNow)
    {
        if (Status != PaymentStatus.Registered)
            return Result.Failure(DomainErrors.Payment.NotRegistered);

        if (contract.Id != ContractId)
            return Result.Failure(DomainErrors.Payment.ContractMismatch);

        var applyResult = contract.ApplyPayment(Amount);
        if (applyResult.IsFailure)
            return applyResult;

        Status = PaymentStatus.Confirmed;
        ConfirmedAtUtc = utcNow;
        RaiseDomainEvent(new PaymentConfirmedDomainEvent(Id, ContractId, StudentId, Amount.Amount, Amount.Currency.Code, utcNow));

        return Result.Success();
    }

    /// <summary>Sets aside part of the payment for a refund the payment service has not yet made.</summary>
    /// <param name="amount">The amount to return; positive, in the payment currency, at most <see cref="RefundableAmount"/>.</param>
    /// <returns>A failure if the payment is not confirmed or the amount is not valid.</returns>
    internal Result ReserveRefund(Money amount)
    {
        var amountResult = ValidateRefundAmount(amount);
        if (amountResult.IsFailure)
            return amountResult;

        PendingRefundAmount += amount;

        return Result.Success();
    }

    /// <summary>Gives back an amount set aside by <see cref="ReserveRefund"/> when the payment service refused to return it.</summary>
    /// <param name="amount">The amount that was set aside.</param>
    internal void ReleaseRefund(Money amount)
    {
        PendingRefundAmount -= amount;
    }

    /// <summary>
    /// Returns part or all of the payment, takes it off the contract's paid amount and raises
    /// <see cref="PaymentRefundedDomainEvent"/>; once all of it is returned, the payment becomes
    /// <see cref="PaymentStatus.Refunded"/>.
    /// </summary>
    /// <param name="contract">The contract of this payment.</param>
    /// <param name="amount">The amount returned.</param>
    /// <param name="wasReserved">Whether the amount was set aside by <see cref="ReserveRefund"/> before.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the payment is not confirmed, the contract is a different one, or the amount is not valid.</returns>
    internal Result CompleteRefund(Contract contract, Money amount, bool wasReserved, DateTime utcNow)
    {
        if (contract.Id != ContractId)
            return Result.Failure(DomainErrors.Payment.ContractMismatch);

        if (wasReserved)
            PendingRefundAmount -= amount;

        var amountResult = ValidateRefundAmount(amount);
        if (amountResult.IsFailure)
        {
            if (wasReserved)
                PendingRefundAmount += amount;

            return amountResult;
        }

        var applyResult = contract.ApplyRefund(amount);
        if (applyResult.IsFailure)
        {
            if (wasReserved)
                PendingRefundAmount += amount;

            return applyResult;
        }

        RefundedAmount += amount;
        if (RefundedAmount == Amount)
        {
            Status = PaymentStatus.Refunded;
            RefundedAtUtc = utcNow;
        }

        RaiseDomainEvent(new PaymentRefundedDomainEvent(Id, ContractId, StudentId, amount.Amount, amount.Currency.Code, utcNow));

        return Result.Success();
    }

    /// <summary>Cancels a payment that was not confirmed: recorded by mistake, or an online payment that failed.</summary>
    /// <param name="reason">Why the payment is cancelled. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the payment is not registered or the reason is invalid.</returns>
    public Result Cancel(string? reason, DateTime utcNow)
    {
        if (Status != PaymentStatus.Registered)
            return Result.Failure(DomainErrors.Payment.NotRegistered);

        var reasonResult = Guard.RequiredText(reason, MaxReasonLength, DomainErrors.Payment.ReasonEmpty, DomainErrors.Payment.ReasonTooLong);
        if (reasonResult.IsFailure)
            return Result.Failure(reasonResult.Error);

        Status = PaymentStatus.Cancelled;
        CancelledAtUtc = utcNow;
        Reason = reasonResult.Value;

        return Result.Success();
    }

    /// <summary>Records the payment service an online payment goes through and the identifier it assigned.</summary>
    /// <param name="provider">The payment service.</param>
    /// <param name="externalReference">The identifier of the payment in that service.</param>
    /// <param name="serviceSendsReceipt">Whether the service sends the customer a receipt of prepayment for it.</param>
    /// <returns>A failure if the payment is not a registered online payment, the service is not defined, or the reference is not valid.</returns>
    public Result StartOnline(PaymentProvider provider, string? externalReference, bool serviceSendsReceipt = false)
    {
        if (Method != PaymentMethod.Online)
            return Result.Failure(DomainErrors.Payment.NotOnline);

        var providerResult = Guard.DefinedEnum(provider, DomainErrors.Payment.ProviderNotDefined);
        if (providerResult.IsFailure)
            return providerResult;

        var referenceResult = SetExternalReference(externalReference);
        if (referenceResult.IsFailure)
            return referenceResult;

        Provider = provider;
        ServiceSentReceipt = serviceSendsReceipt;

        return Result.Success();
    }

    /// <summary>Records or clears the number of the receipt the office gave for the payment.</summary>
    /// <param name="receiptNumber">The number, or <see langword="null"/> to clear it.</param>
    /// <returns>A failure if the payment was cancelled or the number is too long.</returns>
    public Result SetReceiptNumber(string? receiptNumber)
    {
        if (Status == PaymentStatus.Cancelled)
            return Result.Failure(DomainErrors.Payment.Cancelled);

        var receiptResult = Guard.OptionalText(receiptNumber, MaxReceiptNumberLength, DomainErrors.Payment.ReceiptNumberTooLong);
        if (receiptResult.IsFailure)
            return Result.Failure(receiptResult.Error);

        ReceiptNumber = receiptResult.Value;

        return Result.Success();
    }

    /// <summary>Records that the receipt of full settlement was sent for this online payment.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>
    /// A failure if the payment is not a confirmed online payment with a receipt of prepayment, or the receipt was
    /// already sent.
    /// </returns>
    public Result RecordSettlementReceipt(DateTime utcNow)
    {
        if (Method != PaymentMethod.Online || Provider is null)
            return Result.Failure(DomainErrors.Payment.NotOnline);

        if (!ServiceSentReceipt)
            return Result.Failure(DomainErrors.Payment.NoServiceReceipt);

        if (Status != PaymentStatus.Confirmed)
            return Result.Failure(DomainErrors.Payment.NotConfirmed);

        if (SettlementReceiptSentAtUtc is not null)
            return Result.Failure(DomainErrors.Payment.SettlementReceiptSent);

        SettlementReceiptSentAtUtc = utcNow;

        return Result.Success();
    }

    /// <summary>Records the identifier the payment gateway assigned, for an online payment that has started.</summary>
    /// <returns>A failure if the payment is not registered, or the reference is empty or too long.</returns>
    public Result SetExternalReference(string? externalReference)
    {
        if (Status != PaymentStatus.Registered)
            return Result.Failure(DomainErrors.Payment.NotRegistered);

        var referenceResult = Guard.RequiredText(
            externalReference, MaxExternalReferenceLength, DomainErrors.Payment.ExternalReferenceEmpty, DomainErrors.Payment.ExternalReferenceTooLong);
        if (referenceResult.IsFailure)
            return Result.Failure(referenceResult.Error);

        ExternalReference = referenceResult.Value;

        return Result.Success();
    }

    private Result ValidateRefundAmount(Money amount)
    {
        if (Status != PaymentStatus.Confirmed)
            return Result.Failure(DomainErrors.Payment.NotConfirmed);

        if (!amount.HasSameCurrencyAs(Amount))
            return Result.Failure(DomainErrors.Payment.CurrencyMismatch);

        if (!amount.IsPositive)
            return Result.Failure(DomainErrors.Payment.AmountNotPositive);

        return amount > RefundableAmount
            ? Result.Failure(DomainErrors.Payment.RefundExceedsRefundable)
            : Result.Success();
    }
}
