using AutoElite.Application.Contracts;

namespace AutoElite.Application.Payments.Online.CheckOnlinePayment;

/// <summary>Brings the payment in line with the payment service and reports it.</summary>
/// <remarks>
/// A service that does not answer is not an error here: the payment is reported as it stands, and reconciliation
/// settles it later.
/// </remarks>
internal sealed class CheckOnlinePaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IContractRepository contractRepository,
    OnlinePayments onlinePayments,
    ICurrentUser currentUser) : ICommandHandler<CheckOnlinePaymentCommand, OnlinePaymentState>
{
    /// <inheritdoc />
    public async Task<Result<OnlinePaymentState>> Handle(CheckOnlinePaymentCommand command, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(command.PaymentId, cancellationToken);
        var contract = payment is null ? null : await contractRepository.GetByIdAsync(payment.ContractId, cancellationToken);
        if (payment is null || contract is null || payment.Method != PaymentMethod.Online || !MayCheck(contract))
            return Result.Failure<OnlinePaymentState>(ApplicationErrors.NotFound<Payment>());

        var syncResult = await onlinePayments.SyncPaymentAsync(payment, cancellationToken);
        if (syncResult.IsFailure && syncResult.Error.Type is ErrorType.Validation or ErrorType.NotFound)
            return Result.Failure<OnlinePaymentState>(syncResult.Error);

        return new OnlinePaymentState(
            payment.Id, contract.Id, contract.Number, payment.Amount.Amount, payment.Amount.Currency.Code, payment.Status, payment.Reason);
    }

    private bool MayCheck(Contract contract) =>
        currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager) && DataScope.For(currentUser).Includes(contract.BranchId)
            || contract.StudentId == currentUser.UserId;
}
