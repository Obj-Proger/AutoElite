using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;

namespace AutoElite.Application.Payments.Online.StartOnlinePayment;

/// <summary>Records the online payment and opens it in the payment service the school set up.</summary>
internal sealed class StartOnlinePaymentCommandHandler(
    IContractRepository contractRepository,
    IPaymentRepository paymentRepository,
    IRepository<User> userRepository,
    OnlinePayments onlinePayments,
    IPaymentGateway gateway,
    IClientLinks clientLinks,
    ICurrentUser currentUser,
    LocalTimes localTimes,
    TimeProvider timeProvider) : ICommandHandler<StartOnlinePaymentCommand, OnlinePaymentStarted>
{
    /// <inheritdoc />
    public async Task<Result<OnlinePaymentStarted>> Handle(StartOnlinePaymentCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var contract = await contractRepository.GetByIdAsync(command.ContractId, cancellationToken);
        if (contract is null || contract.StudentId != userId)
            return Result.Failure<OnlinePaymentStarted>(ApplicationErrors.NotFound<Contract>());

        if (contract.Status != ContractStatus.Active || !contract.Debt.IsPositive)
            return Result.Failure<OnlinePaymentStarted>(ApplicationErrors.Payment.NothingToPay);

        var accountResult = await onlinePayments.ReadyAccountAsync(cancellationToken);
        if (accountResult.IsFailure)
            return Result.Failure<OnlinePaymentStarted>(accountResult.Error);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var amountResult = await AmountAsync(contract, command.Amount, utcNow, cancellationToken);
        if (amountResult.IsFailure)
            return Result.Failure<OnlinePaymentStarted>(amountResult.Error);

        var amount = amountResult.Value;
        var paymentResult = Payment.Register(
            contract,
            amount,
            PaymentMethod.Online,
            PaymentTexts.Get(PaymentTexts.OnlinePurpose, PaymentTexts.ReceiptCulture),
            externalReference: null,
            userId,
            utcNow);
        if (paymentResult.IsFailure)
            return Result.Failure<OnlinePaymentStarted>(paymentResult.Error);

        var payment = paymentResult.Value;
        var account = accountResult.Value;
        var receipt = await onlinePayments.ReceiptForAsync(contract, cancellationToken);
        var student = await userRepository.GetByIdAsync(userId, cancellationToken);
        var request = new GatewayPaymentRequest(
            payment.Id,
            amount.Amount,
            amount.Currency.Code,
            PaymentTexts.Get(PaymentTexts.OnlineDescription, PaymentTexts.ReceiptCulture, contract.Number),
            clientLinks.PaymentReturn(payment.Id),
            receipt?.CustomerEmail ?? student?.Email.Value,
            receipt);

        var gatewayResult = await gateway.CreatePaymentAsync(account, request, cancellationToken);
        if (gatewayResult.IsFailure)
            return Result.Failure<OnlinePaymentStarted>(gatewayResult.Error);

        var created = gatewayResult.Value;
        if (created.ConfirmationUrl is not { } confirmationUrl)
            return Result.Failure<OnlinePaymentStarted>(ApplicationErrors.PaymentService.Rejected);

        var startResult = payment.StartOnline(account.Provider, created.ExternalId, serviceSendsReceipt: receipt is not null);
        if (startResult.IsFailure)
            return Result.Failure<OnlinePaymentStarted>(startResult.Error);

        paymentRepository.Add(payment);

        return new OnlinePaymentStarted(payment.Id, amount.Amount, amount.Currency.Code, confirmationUrl.AbsoluteUri);
    }

    private async Task<Result<Money>> AmountAsync(Contract contract, decimal? requested, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (requested is { } given)
        {
            var givenResult = Money.Create(given, contract.Price.Currency);
            if (givenResult.IsFailure)
                return givenResult;

            return givenResult.Value.IsPositive && givenResult.Value <= contract.Debt
                ? givenResult
                : Result.Failure<Money>(ApplicationErrors.Payment.AmountOverDebt);
        }

        var today = await localTimes.TodayAsync(utcNow, contract.BranchId, cancellationToken);
        var next = contract.ScheduleOn(today).FirstOrDefault(state => !state.IsPaid);
        if (next is null)
            return contract.Debt;

        var left = next.Installment.Amount - next.Paid;

        return left <= contract.Debt ? left : contract.Debt;
    }
}
