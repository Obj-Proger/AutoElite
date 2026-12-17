namespace AutoElite.Application.Payments.Refunds;

/// <summary>How money goes back to the customer.</summary>
public enum RefundWay
{
    /// <summary>
    /// The way each payment came in: an online payment back through its payment service, the rest by the method it was
    /// paid with.
    /// </summary>
    SameWay = 1,

    /// <summary>In cash at the office.</summary>
    Cash = 2,

    /// <summary>By a bank transfer.</summary>
    BankTransfer = 3
}
