using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace AutoElite.Application.Payments.Online;

/// <summary>
/// Works with the payment service the school set up: builds the account and the receipts, and brings payments and
/// refunds in line with what the service reports. The state is always read from the service itself, never taken from a
/// notification, so a forged notification changes nothing.
/// </summary>
internal sealed partial class OnlinePayments(
    PaymentGatewaySettingsProvider settingsProvider,
    ISecretProtector secretProtector,
    IPaymentGateway gateway,
    IContractRepository contractRepository,
    IPaymentRepository paymentRepository,
    IRepository<User> userRepository,
    IRepository<Course> courseRepository,
    TimeProvider timeProvider,
    ILogger<OnlinePayments> logger)
{
    /// <summary>Gets the account students pay into now.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The account, or a failure if online payment is off or not set up.</returns>
    public async Task<Result<GatewayAccount>> ReadyAccountAsync(CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.IsReady ? Account(settings) : Result.Failure<GatewayAccount>(ApplicationErrors.Payment.OnlineUnavailable);
    }

    /// <summary>
    /// Gets the account of a payment service, for a payment or a refund made through it; it is available while the
    /// service is set up, even with online payment switched off, so that started payments and refunds can finish.
    /// </summary>
    /// <param name="provider">The payment service.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The account, or a failure if that service is no longer set up.</returns>
    public async Task<Result<GatewayAccount>> AccountOfAsync(PaymentProvider provider, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.Provider == provider && settings.ProtectedSecretKey is not null
            ? Account(settings)
            : Result.Failure<GatewayAccount>(ApplicationErrors.Payment.ServiceNotSetUp);
    }

    /// <summary>
    /// Builds the receipt for a contract when the payment service sends receipts: made out to the customer, or to the
    /// student when the student orders alone.
    /// </summary>
    /// <param name="contract">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <param name="evenIfOff">
    /// Whether to build it while receipts are switched off, for a receipt that must follow one sent before.
    /// </param>
    /// <returns>The receipt, or <see langword="null"/> when receipts are not sent or not set up.</returns>
    public async Task<GatewayReceipt?> ReceiptForAsync(Contract contract, CancellationToken cancellationToken, bool evenIfOff = false)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (!(settings.SendsReceipts || evenIfOff) || settings.TaxSystem is not { } taxSystem || settings.VatRate is not { } vatRate)
            return null;

        var itemName = PaymentTexts.Get(PaymentTexts.ReceiptTuition, PaymentTexts.ReceiptCulture, contract.Number);
        if (contract.CustomerOrganization is { } organization)
            return new GatewayReceipt(organization.Name, organization.Email, organization.Phone, organization.TaxNumber, itemName, taxSystem, vatRate);

        if (contract.CustomerPerson is { } person)
            return new GatewayReceipt(person.Name, person.Email, person.Phone, null, itemName, taxSystem, vatRate);

        var student = await userRepository.GetByIdAsync(contract.StudentId, cancellationToken);

        return student is null
            ? null
            : new GatewayReceipt(student.FullName.ToString(), student.Email.Value, student.Phone?.Value, null, itemName, taxSystem, vatRate);
    }

    /// <summary>
    /// Reads an online payment from the payment service and confirms or cancels it to match; a payment the service has
    /// not settled is left as it is.
    /// </summary>
    /// <param name="payment">The online payment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Success, or a failure when the service could not be read or the payment does not match it.</returns>
    public async Task<Result> SyncPaymentAsync(Payment payment, CancellationToken cancellationToken)
    {
        if (payment.Status != PaymentStatus.Registered || payment.Provider is not { } provider || payment.ExternalReference is not { } reference)
            return Result.Success();

        var accountResult = await AccountOfAsync(provider, cancellationToken);
        if (accountResult.IsFailure)
            return accountResult;

        var gatewayResult = await gateway.GetPaymentAsync(accountResult.Value, reference, cancellationToken);
        if (gatewayResult.IsFailure)
            return gatewayResult;

        var found = gatewayResult.Value;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        switch (found.State)
        {
            case GatewayState.Succeeded when found.Amount != payment.Amount.Amount:
                LogAmountMismatch(logger, payment.Id, found.Amount, payment.Amount.Amount);
                return Result.Failure(ApplicationErrors.Payment.ServiceAmountMismatch);

            case GatewayState.Succeeded:
                var contract = await contractRepository.GetByIdAsync(payment.ContractId, cancellationToken);
                return contract is null ? Result.Failure(ApplicationErrors.NotFound<Contract>()) : payment.Confirm(contract, utcNow);

            case GatewayState.Canceled:
                return payment.Cancel(PaymentTexts.Get(PaymentTexts.OnlineCanceled, PaymentTexts.ReceiptCulture), utcNow);

            default:
                return Result.Success();
        }
    }

    /// <summary>
    /// Reads a pending refund from the payment service and completes it or records the refusal to match; a refund still
    /// on its way is left as it is.
    /// </summary>
    /// <param name="refund">The pending refund.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Success, or a failure when the service could not be read.</returns>
    public async Task<Result> SyncRefundAsync(PaymentRefund refund, CancellationToken cancellationToken)
    {
        if (refund.Status != RefundStatus.Pending || refund.ExternalReference is not { } reference)
            return Result.Success();

        var payment = await paymentRepository.GetByIdAsync(refund.PaymentId, cancellationToken);
        if (payment?.Provider is not { } provider)
            return Result.Failure(ApplicationErrors.NotFound<Payment>());

        var accountResult = await AccountOfAsync(provider, cancellationToken);
        if (accountResult.IsFailure)
            return accountResult;

        var gatewayResult = await gateway.GetRefundAsync(accountResult.Value, reference, cancellationToken);
        if (gatewayResult.IsFailure)
            return gatewayResult;

        return await ApplyRefundStateAsync(refund, payment, gatewayResult.Value, cancellationToken);
    }

    /// <summary>Completes a refund or records the refusal as the payment service reported it.</summary>
    /// <param name="refund">The pending refund.</param>
    /// <param name="payment">The payment of the refund.</param>
    /// <param name="found">The refund in the service.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Success, or the failure of the change.</returns>
    public async Task<Result> ApplyRefundStateAsync(
        PaymentRefund refund, Payment payment, GatewayRefund found, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        switch (found.State)
        {
            case GatewayState.Succeeded:
                var contract = await contractRepository.GetByIdAsync(payment.ContractId, cancellationToken);
                return contract is null ? Result.Failure(ApplicationErrors.NotFound<Contract>()) : refund.Complete(payment, contract, utcNow);

            case GatewayState.Canceled:
                return refund.Fail(payment, found.FailureReason, utcNow);

            default:
                return Result.Success();
        }
    }

    /// <summary>Gets the name of the course of a contract, for the description of a payment.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<string?> CourseNameAsync(Contract contract, CancellationToken cancellationToken) =>
        (await courseRepository.GetByIdAsync(contract.CourseId, cancellationToken))?.Name;

    private GatewayAccount Account(PaymentGatewaySettings settings) =>
        new(
            settings.Provider!.Value,
            settings.AccountId,
            secretProtector.Unprotect(settings.ProtectedSecretKey!),
            settings.ProtectedWebhookSecret is { } webhook ? secretProtector.Unprotect(webhook) : null,
            settings.IsTestMode);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "The payment service reports {ServiceAmount} for payment {PaymentId}, which is recorded with {RecordedAmount}.")]
    private static partial void LogAmountMismatch(ILogger logger, Guid paymentId, decimal serviceAmount, decimal recordedAmount);
}
