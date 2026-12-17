using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Payments.Refunds;

/// <summary>
/// Returns money of a contract over its confirmed payments, the latest first. Money returned the way it came in goes
/// back through the payment service for an online payment; that refund finishes when the service reports back.
/// </summary>
/// <remarks>
/// A payment service that does not answer leaves the refund pending; reconciliation asks again later with the same
/// identifier, so the money is never returned twice. A refusal by the service marks the refund failed and keeps the
/// money on the contract. When nothing was returned and nothing is pending, the whole action fails and is not saved.
/// </remarks>
internal sealed class ContractRefunds(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    OnlinePayments onlinePayments,
    IPaymentGateway gateway,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Loads the payments of a contract that money can still come back from, the latest first.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<IReadOnlyList<Payment>> RefundableAsync(Guid contractId, CancellationToken cancellationToken) =>
        paymentRepository.GetRefundableOfContractAsync(contractId, cancellationToken);

    /// <summary>Returns an amount over the given payments, the first payment first.</summary>
    /// <param name="contract">The contract of the payments.</param>
    /// <param name="payments">The payments the money comes back from, in the order to use them.</param>
    /// <param name="amount">The amount to return, in the contract currency.</param>
    /// <param name="way">How the money goes back.</param>
    /// <param name="reason">Why the money is returned. Required.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What happened to the money, or the first failure encountered.</returns>
    public async Task<Result<RefundOutcome>> RefundAsync(
        Contract contract,
        IReadOnlyList<Payment> payments,
        Money amount,
        RefundWay way,
        string? reason,
        CancellationToken cancellationToken)
    {
        var currency = amount.Currency;
        var refundable = payments.Aggregate(Money.Zero(currency), (sum, payment) => sum + payment.RefundableAmount);
        if (amount > refundable)
            return Result.Failure<RefundOutcome>(ApplicationErrors.Refund.ExceedsRefundable);

        var userId = currentUser.GetRequiredUserId();
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var tally = new Tally(currency);
        var left = amount;

        foreach (var payment in payments)
        {
            if (left.Amount <= 0m)
                break;

            var part = payment.RefundableAmount < left ? payment.RefundableAmount : left;
            if (part.Amount <= 0m)
                continue;

            left -= part;
            var partResult = way == RefundWay.SameWay && payment is { Method: PaymentMethod.Online, Provider: not null }
                ? await RefundOnlineAsync(contract, payment, part, reason, userId, utcNow, tally, cancellationToken)
                : RefundOffline(contract, payment, part, MethodOf(payment, way), reason, userId, utcNow, tally);
            if (partResult.IsFailure)
                return Result.Failure<RefundOutcome>(partResult.Error);
        }

        if (tally.Completed.Amount == 0m && tally.Pending.Amount == 0m && tally.FailureError is { } error)
            return Result.Failure<RefundOutcome>(error);

        return new RefundOutcome(tally.Completed.Amount, tally.Pending.Amount, tally.Failed.Amount, currency.Code, tally.FailureReason);
    }

    private static PaymentMethod MethodOf(Payment payment, RefundWay way) =>
        way switch
        {
            RefundWay.Cash => PaymentMethod.Cash,
            RefundWay.BankTransfer => PaymentMethod.BankTransfer,
            // An online payment recorded by hand, outside the payment service, goes back by a bank transfer.
            _ => payment.Method == PaymentMethod.Online ? PaymentMethod.BankTransfer : payment.Method
        };

    private Result RefundOffline(
        Contract contract,
        Payment payment,
        Money part,
        PaymentMethod method,
        string? reason,
        Guid userId,
        DateTime utcNow,
        Tally tally)
    {
        var refundResult = PaymentRefund.Record(payment, contract, part, method, reason, externalReference: null, userId, utcNow);
        if (refundResult.IsFailure)
            return refundResult;

        refundRepository.Add(refundResult.Value);
        tally.Completed += part;

        return Result.Success();
    }

    private async Task<Result> RefundOnlineAsync(
        Contract contract,
        Payment payment,
        Money part,
        string? reason,
        Guid userId,
        DateTime utcNow,
        Tally tally,
        CancellationToken cancellationToken)
    {
        if (payment.ExternalReference is not { } paymentReference)
            return Result.Failure(ApplicationErrors.Refund.PaymentNotInService);

        var accountResult = await onlinePayments.AccountOfAsync(payment.Provider!.Value, cancellationToken);
        if (accountResult.IsFailure)
            return accountResult;

        var refundResult = PaymentRefund.Request(payment, part, reason, userId, utcNow);
        if (refundResult.IsFailure)
            return refundResult;

        var refund = refundResult.Value;
        refundRepository.Add(refund);

        var receipt = await onlinePayments.ReceiptForAsync(contract, cancellationToken);
        var request = new GatewayRefundRequest(refund.Id, paymentReference, part.Amount, part.Currency.Code, refund.Reason, receipt);
        var gatewayResult = await gateway.RefundAsync(accountResult.Value, request, cancellationToken);
        if (gatewayResult.IsFailure)
        {
            // Nothing is known about a refund the service did not answer for: it stays pending and is asked for again.
            if (gatewayResult.Error.Type != ErrorType.Validation)
            {
                tally.Pending += part;
                return Result.Success();
            }

            tally.Fail(part, gatewayResult.Error);
            return refund.Fail(payment, gatewayResult.Error.Message, utcNow);
        }

        var found = gatewayResult.Value;
        var referenceResult = refund.SetExternalReference(found.ExternalId);
        if (referenceResult.IsFailure)
            return referenceResult;

        var stateResult = await onlinePayments.ApplyRefundStateAsync(refund, payment, found, cancellationToken);
        if (stateResult.IsFailure)
            return stateResult;

        switch (refund.Status)
        {
            case RefundStatus.Completed:
                tally.Completed += part;
                break;
            case RefundStatus.Failed:
                tally.Fail(part, ApplicationErrors.PaymentService.Rejected with { Message = found.FailureReason ?? string.Empty });
                break;
            default:
                tally.Pending += part;
                break;
        }

        return Result.Success();
    }

    /// <summary>Adds up what happened to the parts of a refund.</summary>
    private sealed class Tally(Currency currency)
    {
        public Money Completed { get; set; } = Money.Zero(currency);

        public Money Pending { get; set; } = Money.Zero(currency);

        public Money Failed { get; private set; } = Money.Zero(currency);

        public Error? FailureError { get; private set; }

        public string? FailureReason { get; private set; }

        public void Fail(Money part, Error error)
        {
            Failed += part;
            FailureError ??= error;
            FailureReason ??= string.IsNullOrWhiteSpace(error.Message) ? null : error.Message;
        }
    }
}
