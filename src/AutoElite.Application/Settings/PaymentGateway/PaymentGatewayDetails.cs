namespace AutoElite.Application.Settings.PaymentGateway;

/// <summary>
/// The payment service the school takes online payments through. Keys are never shown, only a hint to recognise them
/// by.
/// </summary>
/// <param name="Provider">The payment service, if one is set up.</param>
/// <param name="AccountId">The shop identifier (YooKassa).</param>
/// <param name="SecretKeyHint">A hint of the secret key, such as its prefix and last four characters.</param>
/// <param name="HasWebhookSecret">Whether the secret that signs notifications (Stripe) is set.</param>
/// <param name="IsTestMode">Whether the account is a test one.</param>
/// <param name="CheckedAtUtc">When the connection was last checked and worked, in UTC; empty after a change.</param>
/// <param name="IsEnabled">Whether students can pay online.</param>
/// <param name="IsReady">Whether students can pay online now: switched on, set up and checked.</param>
/// <param name="ReceiptsEnabled">Whether the service sends receipts under Federal Law 54-FZ.</param>
/// <param name="TaxSystem">The school's tax system, for the receipts.</param>
/// <param name="VatRate">The VAT rate of the school's services, for the receipts.</param>
/// <param name="SendSettlementReceipts">Whether a receipt of full settlement is sent when a contract is completed.</param>
public sealed record PaymentGatewayDetails(
    PaymentProvider? Provider,
    string? AccountId,
    string? SecretKeyHint,
    bool HasWebhookSecret,
    bool IsTestMode,
    DateTime? CheckedAtUtc,
    bool IsEnabled,
    bool IsReady,
    bool ReceiptsEnabled,
    TaxSystem? TaxSystem,
    VatRate? VatRate,
    bool SendSettlementReceipts)
{
    /// <summary>Describes the settings.</summary>
    /// <param name="settings">The settings.</param>
    internal static PaymentGatewayDetails From(PaymentGatewaySettings settings) =>
        new(
            settings.Provider,
            settings.AccountId,
            settings.SecretKeyHint,
            settings.ProtectedWebhookSecret is not null,
            settings.IsTestMode,
            settings.CheckedAtUtc,
            settings.IsEnabled,
            settings.IsReady,
            settings.ReceiptsEnabled,
            settings.TaxSystem,
            settings.VatRate,
            settings.SendSettlementReceipts);
}
