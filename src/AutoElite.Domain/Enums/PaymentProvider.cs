namespace AutoElite.Domain.Enums;

/// <summary>A payment service through which students pay online.</summary>
public enum PaymentProvider
{
    /// <summary>YooKassa: cards and the Faster Payments System in Russia, with receipts under Federal Law 54-FZ.</summary>
    YooKassa = 1,

    /// <summary>Stripe: card payments for schools outside Russia.</summary>
    Stripe = 2
}
