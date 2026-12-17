namespace AutoElite.Domain.Enums;

/// <summary>
/// The status of a refund: <see cref="Pending"/> while the payment service returns the money, then
/// <see cref="Completed"/> or <see cref="Failed"/>. A refund made by hand is completed at once.
/// </summary>
public enum RefundStatus
{
    /// <summary>Sent to the payment service, which has not yet returned the money.</summary>
    Pending = 1,

    /// <summary>The money was returned and taken off the contract; final.</summary>
    Completed = 2,

    /// <summary>The payment service refused; nothing was returned; final.</summary>
    Failed = 3
}
