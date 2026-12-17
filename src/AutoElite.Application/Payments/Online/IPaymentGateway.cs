namespace AutoElite.Application.Payments.Online;

/// <summary>
/// A payment service students pay through online: YooKassa or Stripe. The infrastructure layer talks to the service
/// named by the account; amounts are in major units of the currency.
/// </summary>
/// <remarks>
/// Failures follow one contract, which callers rely on to decide whether to try again: a
/// <see cref="ErrorType.Validation"/> error means the service answered and refused, so nothing happened; any other
/// error, typically <see cref="ApplicationErrors.PaymentService.Unreachable"/>, means the outcome is unknown and the same
/// call, which carries the same idempotency key, may be repeated.
/// </remarks>
public interface IPaymentGateway
{
    /// <summary>Checks that the account and its key are accepted by the payment service.</summary>
    /// <param name="account">The school's account.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Success, or a failure saying why the service refused.</returns>
    Task<Result> CheckAsync(GatewayAccount account, CancellationToken cancellationToken = default);

    /// <summary>Starts a payment the student confirms on the service's page.</summary>
    /// <param name="account">The school's account.</param>
    /// <param name="request">What to charge.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The payment in the service, with the address of its page.</returns>
    Task<Result<GatewayPayment>> CreatePaymentAsync(
        GatewayAccount account, GatewayPaymentRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reads the state of a payment.</summary>
    /// <param name="account">The school's account.</param>
    /// <param name="externalId">The identifier the service gave the payment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The payment in the service.</returns>
    Task<Result<GatewayPayment>> GetPaymentAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken = default);

    /// <summary>Returns money of a payment, all of it or a part.</summary>
    /// <param name="account">The school's account.</param>
    /// <param name="request">What to return.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The refund in the service.</returns>
    Task<Result<GatewayRefund>> RefundAsync(GatewayAccount account, GatewayRefundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reads the state of a refund.</summary>
    /// <param name="account">The school's account.</param>
    /// <param name="externalId">The identifier the service gave the refund.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The refund in the service.</returns>
    Task<Result<GatewayRefund>> GetRefundAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends the receipt of full settlement for a payment made in advance, once the service was provided; only services
    /// that send receipts support it.
    /// </summary>
    /// <param name="account">The school's account.</param>
    /// <param name="request">The payment and its receipt.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Success, or a failure saying why the service refused.</returns>
    Task<Result> SendSettlementReceiptAsync(
        GatewayAccount account, GatewaySettlementRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a notification the service sent: which payment or refund changed. A signed notification whose signature
    /// does not match fails; the state itself is always read again from the service before it is trusted.
    /// </summary>
    /// <param name="account">The school's account.</param>
    /// <param name="body">The body of the notification.</param>
    /// <param name="signature">The signature header, if the service signs its notifications.</param>
    /// <param name="utcNow">The current UTC time, to reject old signed notifications.</param>
    /// <returns>What changed, <see langword="null"/> for a notification of something else, or a failure.</returns>
    Result<GatewayNotification?> ReadNotification(GatewayAccount account, string body, string? signature, DateTimeOffset utcNow);
}

/// <summary>The school's account in a payment service, with its keys in the clear for the call.</summary>
/// <param name="Provider">The payment service.</param>
/// <param name="AccountId">The shop identifier (YooKassa).</param>
/// <param name="SecretKey">The secret key.</param>
/// <param name="WebhookSecret">The secret that signs notifications (Stripe), if set.</param>
/// <param name="IsTestMode">Whether the account is a test one.</param>
public sealed record GatewayAccount(PaymentProvider Provider, string? AccountId, string SecretKey, string? WebhookSecret, bool IsTestMode)
{
    /// <inheritdoc />
    public override string ToString() => $"{Provider} account {AccountId}";
}

/// <summary>The state of a payment or a refund in the payment service.</summary>
public enum GatewayState
{
    /// <summary>Not finished yet: the student has not paid, or the money is on its way back.</summary>
    Pending = 1,

    /// <summary>The money moved.</summary>
    Succeeded = 2,

    /// <summary>Cancelled or refused; nothing moved.</summary>
    Canceled = 3
}

/// <summary>A receipt under Federal Law 54-FZ that the payment service sends to the customer.</summary>
/// <param name="CustomerName">Whom the receipt is made out to.</param>
/// <param name="CustomerEmail">Where the receipt goes, if by email.</param>
/// <param name="CustomerPhone">Where the receipt goes, if by text message.</param>
/// <param name="CustomerTaxNumber">The taxpayer number of an organization that pays.</param>
/// <param name="ItemName">What the payment is for.</param>
/// <param name="TaxSystem">The school's tax system.</param>
/// <param name="VatRate">The VAT rate.</param>
public sealed record GatewayReceipt(
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? CustomerTaxNumber,
    string ItemName,
    TaxSystem TaxSystem,
    VatRate VatRate);

/// <summary>A payment to start in the payment service.</summary>
/// <param name="PaymentId">The payment in the school's records; it makes the call safe to repeat.</param>
/// <param name="Amount">The amount.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="Description">What the payment is for, as the student sees it.</param>
/// <param name="ReturnUrl">Where the service sends the student back.</param>
/// <param name="CustomerEmail">The payer's email, if known.</param>
/// <param name="Receipt">The receipt of prepayment, when the service sends receipts.</param>
public sealed record GatewayPaymentRequest(
    Guid PaymentId, decimal Amount, string Currency, string Description, Uri ReturnUrl, string? CustomerEmail, GatewayReceipt? Receipt);

/// <summary>A payment in the payment service.</summary>
/// <param name="ExternalId">The identifier the service gave it.</param>
/// <param name="State">Its state.</param>
/// <param name="ConfirmationUrl">The page where the student pays, while it is pending.</param>
/// <param name="Amount">The amount, as the service has it.</param>
public sealed record GatewayPayment(string ExternalId, GatewayState State, Uri? ConfirmationUrl, decimal Amount);

/// <summary>A refund to make in the payment service.</summary>
/// <param name="RefundId">The refund in the school's records; it makes the call safe to repeat.</param>
/// <param name="PaymentExternalId">The identifier the service gave the payment.</param>
/// <param name="Amount">The amount to return.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="Reason">Why the money is returned.</param>
/// <param name="Receipt">The receipt of the refund, when the service sends receipts.</param>
public sealed record GatewayRefundRequest(
    Guid RefundId, string PaymentExternalId, decimal Amount, string Currency, string Reason, GatewayReceipt? Receipt);

/// <summary>A refund in the payment service.</summary>
/// <param name="ExternalId">The identifier the service gave it.</param>
/// <param name="State">Its state.</param>
/// <param name="FailureReason">Why the service refused, if it did.</param>
public sealed record GatewayRefund(string ExternalId, GatewayState State, string? FailureReason);

/// <summary>A receipt of full settlement for a payment made in advance.</summary>
/// <param name="PaymentId">The payment in the school's records; it makes the call safe to repeat.</param>
/// <param name="PaymentExternalId">The identifier the service gave the payment.</param>
/// <param name="Amount">The amount paid in advance and not returned.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="Receipt">The receipt.</param>
public sealed record GatewaySettlementRequest(
    Guid PaymentId, string PaymentExternalId, decimal Amount, string Currency, GatewayReceipt Receipt);

/// <summary>What a notification of the payment service is about.</summary>
public enum GatewayObjectKind
{
    /// <summary>A payment.</summary>
    Payment = 1,

    /// <summary>A refund.</summary>
    Refund = 2
}

/// <summary>A payment or a refund a notification says has changed.</summary>
/// <param name="Kind">Whether it is a payment or a refund.</param>
/// <param name="ExternalId">The identifier the service gave it.</param>
public sealed record GatewayNotification(GatewayObjectKind Kind, string ExternalId);

/// <summary>Protects keys at rest, so that the database never holds them in the clear.</summary>
public interface ISecretProtector
{
    /// <summary>Protects a key.</summary>
    /// <param name="secret">The key in the clear.</param>
    /// <returns>The protected key.</returns>
    string Protect(string secret);

    /// <summary>Reads a protected key back.</summary>
    /// <param name="protectedSecret">The protected key.</param>
    /// <returns>The key in the clear.</returns>
    string Unprotect(string protectedSecret);
}
