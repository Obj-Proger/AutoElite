namespace AutoElite.Application.Payments.Refunds;

/// <summary>What happened to the money of a refund.</summary>
/// <param name="Completed">The amount returned now.</param>
/// <param name="Pending">The amount the payment service is still returning; it comes back on its own.</param>
/// <param name="Failed">The amount the payment service refused to return.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="FailureReason">Why the payment service refused, as it said, if it did.</param>
public sealed record RefundOutcome(decimal Completed, decimal Pending, decimal Failed, string Currency, string? FailureReason);
