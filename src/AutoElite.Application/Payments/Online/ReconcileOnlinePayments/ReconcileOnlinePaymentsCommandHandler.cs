using AutoElite.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace AutoElite.Application.Payments.Online.ReconcileOnlinePayments;

/// <summary>Goes over open payments, pending refunds and settlements due, a batch of each per run.</summary>
/// <remarks>
/// One item that fails is logged and left for the next run, so that it does not hold back the others. A payment is
/// left to its notification for the first minutes, while the payer is still on the service's page.
/// </remarks>
internal sealed partial class ReconcileOnlinePaymentsCommandHandler(
    OnlinePayments onlinePayments,
    PaymentGatewaySettingsProvider settingsProvider,
    IPaymentGateway gateway,
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IContractRepository contractRepository,
    TimeProvider timeProvider,
    ILogger<ReconcileOnlinePaymentsCommandHandler> logger) : ICommandHandler<ReconcileOnlinePaymentsCommand>
{
    /// <summary>The most items of each kind handled in one run.</summary>
    public const int BatchSize = 50;

    /// <summary>How long a new payment is left to its notification.</summary>
    public static readonly TimeSpan NotificationGrace = TimeSpan.FromMinutes(3);

    /// <inheritdoc />
    public async Task<Result> Handle(ReconcileOnlinePaymentsCommand command, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var payment in await paymentRepository.GetOpenOnlineAsync(utcNow - NotificationGrace, BatchSize, cancellationToken))
        {
            var result = await onlinePayments.SyncPaymentAsync(payment, cancellationToken);
            if (result.IsFailure)
                LogFailure(logger, "payment", payment.Id, result.Error.Code);
        }

        foreach (var refund in await refundRepository.GetPendingAsync(BatchSize, cancellationToken))
        {
            var result = refund.ExternalReference is null
                ? await RetryRefundAsync(refund, cancellationToken)
                : await onlinePayments.SyncRefundAsync(refund, cancellationToken);
            if (result.IsFailure)
                LogFailure(logger, "refund", refund.Id, result.Error.Code);
        }

        if (!(await settingsProvider.GetAsync(cancellationToken)).SendSettlementReceipts)
            return Result.Success();

        foreach (var payment in await paymentRepository.GetAwaitingSettlementAsync(BatchSize, cancellationToken))
        {
            var result = await SettleAsync(payment, utcNow, cancellationToken);
            if (result.IsFailure)
                LogFailure(logger, "settlement receipt", payment.Id, result.Error.Code);
        }

        return Result.Success();
    }

    /// <summary>
    /// Sends a refund the service did not answer for once more, with the same identifier, so that the service makes it
    /// at most once and tells how it stands.
    /// </summary>
    private async Task<Result> RetryRefundAsync(PaymentRefund refund, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(refund.PaymentId, cancellationToken);
        var contract = await contractRepository.GetByIdAsync(refund.ContractId, cancellationToken);
        if (payment?.Provider is not { } provider || payment.ExternalReference is not { } paymentReference || contract is null)
            return Result.Failure(ApplicationErrors.NotFound<Payment>());

        var accountResult = await onlinePayments.AccountOfAsync(provider, cancellationToken);
        if (accountResult.IsFailure)
            return accountResult;

        var receipt = await onlinePayments.ReceiptForAsync(contract, cancellationToken);
        var request = new GatewayRefundRequest(
            refund.Id, paymentReference, refund.Amount.Amount, refund.Amount.Currency.Code, refund.Reason, receipt);
        var gatewayResult = await gateway.RefundAsync(accountResult.Value, request, cancellationToken);
        if (gatewayResult.IsFailure)
        {
            return gatewayResult.Error.Type == ErrorType.Validation
                ? refund.Fail(payment, gatewayResult.Error.Message, timeProvider.GetUtcNow().UtcDateTime)
                : gatewayResult;
        }

        var referenceResult = refund.SetExternalReference(gatewayResult.Value.ExternalId);

        return referenceResult.IsFailure
            ? referenceResult
            : await onlinePayments.ApplyRefundStateAsync(refund, payment, gatewayResult.Value, cancellationToken);
    }

    private async Task<Result> SettleAsync(Payment payment, DateTime utcNow, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(payment.ContractId, cancellationToken);
        if (contract is null || payment.Provider is not { } provider || payment.ExternalReference is not { } reference)
            return Result.Failure(ApplicationErrors.NotFound<Payment>());

        var accountResult = await onlinePayments.AccountOfAsync(provider, cancellationToken);
        if (accountResult.IsFailure)
            return accountResult;

        // Receipts may have been switched off since the payment: the settlement still follows its prepayment receipt.
        var receipt = await onlinePayments.ReceiptForAsync(contract, cancellationToken, evenIfOff: true);
        if (receipt is null)
            return Result.Failure(ApplicationErrors.PaymentService.ReceiptsNotSetUp);

        var settled = payment.Amount - payment.RefundedAmount;
        var request = new GatewaySettlementRequest(payment.Id, reference, settled.Amount, settled.Currency.Code, receipt);
        var sendResult = await gateway.SendSettlementReceiptAsync(accountResult.Value, request, cancellationToken);

        return sendResult.IsFailure ? sendResult : payment.RecordSettlementReceipt(utcNow);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reconciling online {Item} {Id} failed with {ErrorCode}; it is retried on the next run.")]
    private static partial void LogFailure(ILogger logger, string item, Guid id, string errorCode);
}
