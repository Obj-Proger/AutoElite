namespace AutoElite.Application.Payments.Online.HandlePaymentNotification;

/// <summary>Reads the notification and brings the payment or refund it names in line with the service.</summary>
/// <remarks>
/// A notification about something the school did not start, or that the service is not set up for, is accepted and
/// ignored, so that the service stops sending it. A failure to read the service makes it send the notification again.
/// </remarks>
internal sealed class HandlePaymentNotificationCommandHandler(
    OnlinePayments onlinePayments,
    IPaymentGateway gateway,
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    TimeProvider timeProvider) : ICommandHandler<HandlePaymentNotificationCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(HandlePaymentNotificationCommand command, CancellationToken cancellationToken)
    {
        var accountResult = await onlinePayments.AccountOfAsync(command.Provider, cancellationToken);
        if (accountResult.IsFailure)
            return Result.Success();

        var noticeResult = gateway.ReadNotification(accountResult.Value, command.Body, command.Signature, timeProvider.GetUtcNow());
        if (noticeResult.IsFailure)
            return noticeResult;

        switch (noticeResult.Value)
        {
            case { Kind: GatewayObjectKind.Payment } notice:
                var payment = await paymentRepository.GetByExternalReferenceAsync(notice.ExternalId, cancellationToken);
                return payment is null ? Result.Success() : await onlinePayments.SyncPaymentAsync(payment, cancellationToken);

            case { Kind: GatewayObjectKind.Refund } notice:
                var refund = await refundRepository.GetByExternalReferenceAsync(notice.ExternalId, cancellationToken);
                return refund is null ? Result.Success() : await onlinePayments.SyncRefundAsync(refund, cancellationToken);

            default:
                return Result.Success();
        }
    }
}
