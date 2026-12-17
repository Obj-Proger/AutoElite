using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// How students pay online: the payment service, the school's account in it, and the receipts it sends under
/// Federal Law 54-FZ.
/// </summary>
/// <remarks>
/// <para>
/// The school has one such record, created switched off. Keys are stored only as the application layer protected
/// them, with a short hint to recognise the key by; the domain never sees a key in the clear.
/// </para>
/// <para>
/// Changing the service, the account or a key needs a new check of the connection before students can pay again.
/// </para>
/// </remarks>
public sealed class PaymentGatewaySettings : AuditableEntity
{
    /// <summary>The longest identifier of the school's account in the payment service.</summary>
    public const int MaxAccountIdLength = 100;

    /// <summary>The longest protected key.</summary>
    public const int MaxProtectedKeyLength = 4000;

    /// <summary>The longest hint of a key.</summary>
    public const int MaxKeyHintLength = 40;

    /// <summary>Gets the payment service, or <see langword="null"/> if none was chosen.</summary>
    public PaymentProvider? Provider { get; private set; }

    /// <summary>Gets the identifier of the school's account: the shop identifier in YooKassa; not used by Stripe.</summary>
    public string? AccountId { get; private set; }

    /// <summary>Gets the secret key, as protected by the application layer.</summary>
    public string? ProtectedSecretKey { get; private set; }

    /// <summary>Gets a hint to recognise the secret key by, such as its prefix and last four characters.</summary>
    public string? SecretKeyHint { get; private set; }

    /// <summary>Gets the secret that signs the service's notifications, as protected by the application layer; Stripe only.</summary>
    public string? ProtectedWebhookSecret { get; private set; }

    /// <summary>Gets a value indicating whether the account is a test one, where no money moves.</summary>
    public bool IsTestMode { get; private set; }

    /// <summary>Gets the UTC time the connection was last checked and worked, or <see langword="null"/> if not since it changed.</summary>
    public DateTime? CheckedAtUtc { get; private set; }

    /// <summary>Gets a value indicating whether students can pay online.</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>Gets a value indicating whether the payment service sends receipts under Federal Law 54-FZ; YooKassa only.</summary>
    public bool ReceiptsEnabled { get; private set; }

    /// <summary>Gets the school's tax system, printed on receipts.</summary>
    public TaxSystem? TaxSystem { get; private set; }

    /// <summary>Gets the VAT rate of the school's services, printed on receipts.</summary>
    public VatRate? VatRate { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a receipt of full settlement is sent for each online payment once its contract
    /// is completed, since every part was paid in advance.
    /// </summary>
    public bool SendSettlementReceipts { get; private set; } = true;

    /// <summary>Gets a value indicating whether students can pay online right now.</summary>
    public bool IsReady => IsEnabled && Provider is not null && ProtectedSecretKey is not null && CheckedAtUtc is not null;

    /// <summary>Gets a value indicating whether receipts are sent with online payments right now.</summary>
    public bool SendsReceipts => ReceiptsEnabled && Provider == PaymentProvider.YooKassa;

    private PaymentGatewaySettings(Guid id) : base(id)
    {
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PaymentGatewaySettings()
    {
    }

    /// <summary>Creates the settings with no payment service and online payment switched off.</summary>
    /// <returns>The settings.</returns>
    public static PaymentGatewaySettings CreateDefault() => new(Guid.CreateVersion7());

    /// <summary>
    /// Sets the payment service and the school's account in it. A change of the service, the account or a key needs
    /// a new check of the connection.
    /// </summary>
    /// <param name="provider">The payment service.</param>
    /// <param name="accountId">The shop identifier, required for YooKassa; ignored for Stripe.</param>
    /// <param name="secretKey">The new secret key with its hint, or <see langword="null"/> to keep the current one.</param>
    /// <param name="webhookSecret">The new notification secret (Stripe), or <see langword="null"/> to keep the current one.</param>
    /// <param name="isTestMode">Whether the account is a test one.</param>
    /// <returns>A failure if the service is not defined, a value is missing or too long.</returns>
    public Result Configure(
        PaymentProvider provider, string? accountId, ProtectedKey? secretKey, string? webhookSecret, bool isTestMode)
    {
        var providerResult = Guard.DefinedEnum(provider, DomainErrors.PaymentGatewaySettings.ProviderNotDefined);
        if (providerResult.IsFailure)
            return providerResult;

        string? account = null;
        if (provider == PaymentProvider.YooKassa)
        {
            var accountResult = Guard.RequiredText(
                accountId, MaxAccountIdLength, DomainErrors.PaymentGatewaySettings.AccountIdEmpty, DomainErrors.PaymentGatewaySettings.AccountIdTooLong);
            if (accountResult.IsFailure)
                return accountResult;

            account = accountResult.Value;
        }

        var providerChanged = Provider != provider;
        if (secretKey is null && (providerChanged || ProtectedSecretKey is null))
            return Result.Failure(DomainErrors.PaymentGatewaySettings.SecretKeyRequired);

        if (secretKey is not null && (string.IsNullOrWhiteSpace(secretKey.Value) || secretKey.Value.Length > MaxProtectedKeyLength
            || secretKey.Hint.Length > MaxKeyHintLength))
            return Result.Failure(DomainErrors.PaymentGatewaySettings.KeyNotValid);

        if (webhookSecret is not null && (string.IsNullOrWhiteSpace(webhookSecret) || webhookSecret.Length > MaxProtectedKeyLength))
            return Result.Failure(DomainErrors.PaymentGatewaySettings.KeyNotValid);

        if (providerChanged || account != AccountId || secretKey is not null || webhookSecret is not null || isTestMode != IsTestMode)
            CheckedAtUtc = null;

        Provider = provider;
        AccountId = account;
        IsTestMode = isTestMode;
        if (secretKey is not null)
        {
            ProtectedSecretKey = secretKey.Value;
            SecretKeyHint = secretKey.Hint;
        }

        if (provider != PaymentProvider.Stripe)
            ProtectedWebhookSecret = null;
        else if (webhookSecret is not null || providerChanged)
            ProtectedWebhookSecret = webhookSecret;

        if (provider != PaymentProvider.YooKassa)
            ReceiptsEnabled = false;

        return Result.Success();
    }

    /// <summary>Records that the connection to the payment service was checked and works.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if no payment service is set up.</returns>
    public Result MarkChecked(DateTime utcNow)
    {
        if (Provider is null || ProtectedSecretKey is null)
            return Result.Failure(DomainErrors.PaymentGatewaySettings.NotConfigured);

        CheckedAtUtc = utcNow;

        return Result.Success();
    }

    /// <summary>Lets students pay online, or stops it.</summary>
    /// <param name="enabled">Whether students can pay online.</param>
    /// <returns>A failure if online payment is switched on before the connection was checked.</returns>
    public Result SetEnabled(bool enabled)
    {
        if (enabled && (Provider is null || ProtectedSecretKey is null || CheckedAtUtc is null))
            return Result.Failure(DomainErrors.PaymentGatewaySettings.NotChecked);

        IsEnabled = enabled;

        return Result.Success();
    }

    /// <summary>Sets whether the payment service sends receipts and what they say about the school's taxes.</summary>
    /// <param name="enabled">Whether receipts are sent; only YooKassa sends them.</param>
    /// <param name="taxSystem">The school's tax system; required when receipts are sent.</param>
    /// <param name="vatRate">The VAT rate of the school's services; required when receipts are sent.</param>
    /// <param name="sendSettlementReceipts">Whether to send a receipt of full settlement when a contract is completed.</param>
    /// <returns>A failure if receipts are asked of a service that does not send them, or a value is missing or not defined.</returns>
    public Result UpdateReceipts(bool enabled, TaxSystem? taxSystem, VatRate? vatRate, bool sendSettlementReceipts)
    {
        if (taxSystem is { } tax && !Enum.IsDefined(tax))
            return Result.Failure(DomainErrors.PaymentGatewaySettings.TaxSystemNotDefined);

        if (vatRate is { } vat && !Enum.IsDefined(vat))
            return Result.Failure(DomainErrors.PaymentGatewaySettings.VatRateNotDefined);

        if (enabled)
        {
            if (Provider != PaymentProvider.YooKassa)
                return Result.Failure(DomainErrors.PaymentGatewaySettings.ReceiptsNotSupported);

            if (taxSystem is null || vatRate is null)
                return Result.Failure(DomainErrors.PaymentGatewaySettings.ReceiptDetailsMissing);
        }

        ReceiptsEnabled = enabled;
        TaxSystem = taxSystem;
        VatRate = vatRate;
        SendSettlementReceipts = sendSettlementReceipts;

        return Result.Success();
    }
}

/// <summary>A key as the application layer protected it, with a hint to recognise it by.</summary>
/// <param name="Value">The protected key.</param>
/// <param name="Hint">A hint such as the key's prefix and last four characters; never the whole key.</param>
public sealed record ProtectedKey(string Value, string Hint);
