using AutoElite.Application.Payments.Refunds;

namespace AutoElite.Application.Payments.RefundPayment;

/// <summary>Returns the rest of the payment against its contract.</summary>
internal sealed class RefundPaymentCommandHandler(PaymentAccess paymentAccess, ContractRefunds contractRefunds)
    : ICommandHandler<RefundPaymentCommand, RefundOutcome>
{
    /// <inheritdoc />
    public async Task<Result<RefundOutcome>> Handle(RefundPaymentCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await paymentAccess.LoadAsync(command.PaymentId, cancellationToken);
        if (loadResult.IsFailure)
            return Result.Failure<RefundOutcome>(loadResult.Error);

        var (payment, contract) = loadResult.Value;
        if (payment.RefundableAmount.Amount <= 0m)
            return Result.Failure<RefundOutcome>(ApplicationErrors.Refund.NothingToRefund);

        return await contractRefunds.RefundAsync(
            contract, [payment], payment.RefundableAmount, RefundWay.SameWay, command.Reason, cancellationToken);
    }
}
