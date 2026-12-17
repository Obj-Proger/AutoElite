namespace AutoElite.Application.Payments.Refunds.GetRefundEstimate;

/// <summary>
/// A hint for a refund: what was paid, what of it the training received so far is worth, and the payments money can
/// come back from. The staff member decides the amount.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="Paid">What has been paid and not returned.</param>
/// <param name="Theory">The theory: its price and how much of it was attended.</param>
/// <param name="Practice">The practice: its price and how many hours were driven.</param>
/// <param name="ServicesProvided">The price of the additional services already provided.</param>
/// <param name="Suggested">What is left after the training received, the suggested amount to return.</param>
/// <param name="Refundable">The most that can be returned: what is left of the confirmed payments.</param>
/// <param name="CanTerminate">Whether the contract can be terminated in the same action.</param>
/// <param name="Payments">The payments money can come back from, the latest first.</param>
public sealed record RefundEstimateDetails(
    Guid ContractId,
    string Currency,
    decimal Paid,
    RefundEstimatePartDetails Theory,
    RefundEstimatePartDetails Practice,
    decimal ServicesProvided,
    decimal Suggested,
    decimal Refundable,
    bool CanTerminate,
    IReadOnlyList<RefundablePaymentDetails> Payments);

/// <summary>A part of the training in a refund estimate.</summary>
/// <param name="Price">The price of the part.</param>
/// <param name="Done">How much of it was received: lessons attended or hours driven.</param>
/// <param name="Total">How much of it there is in all.</param>
/// <param name="Used">What the received part is worth.</param>
public sealed record RefundEstimatePartDetails(decimal Price, decimal Done, decimal Total, decimal Used);

/// <summary>A payment money can come back from.</summary>
/// <param name="PaymentId">The payment.</param>
/// <param name="ConfirmedAtUtc">When it was confirmed, in UTC.</param>
/// <param name="Method">How it was paid.</param>
/// <param name="Provider">The payment service of an online payment.</param>
/// <param name="Amount">The amount paid.</param>
/// <param name="Refundable">What can still be returned from it.</param>
public sealed record RefundablePaymentDetails(
    Guid PaymentId, DateTime? ConfirmedAtUtc, PaymentMethod Method, PaymentProvider? Provider, decimal Amount, decimal Refundable);
