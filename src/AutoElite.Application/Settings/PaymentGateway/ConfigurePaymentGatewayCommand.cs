using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Settings.PaymentGateway;

/// <summary>
/// Sets the payment service and the school's account in it. The keys are stored protected and never shown again; a
/// change needs a new check of the connection before students can pay.
/// </summary>
/// <param name="Provider">The payment service.</param>
/// <param name="AccountId">The shop identifier, required for YooKassa.</param>
/// <param name="SecretKey">A new secret key, or empty to keep the current one.</param>
/// <param name="WebhookSecret">A new secret that signs notifications (Stripe), or empty to keep the current one.</param>
/// <param name="IsTestMode">Whether the account is a test one.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ConfigurePaymentGatewayCommand(
    PaymentProvider Provider, string? AccountId, string? SecretKey, string? WebhookSecret, bool IsTestMode) : ICommand<PaymentGatewayDetails>;

/// <summary>Protects the new keys and updates the settings.</summary>
internal sealed class ConfigurePaymentGatewayCommandHandler(
    PaymentGatewaySettingsProvider settingsProvider, ISecretProtector secretProtector)
    : ICommandHandler<ConfigurePaymentGatewayCommand, PaymentGatewayDetails>
{
    /// <summary>How many characters of the end of a key the hint shows.</summary>
    public const int HintTailLength = 4;

    /// <summary>Keys shorter than this get no hint of their start or end beyond two characters.</summary>
    public const int ShortKeyLength = 16;

    /// <summary>The longest prefix, such as <c>sk_live_</c>, the hint shows.</summary>
    public const int MaxHintPrefixLength = 8;

    /// <summary>The shortest key whose last two characters a hint shows.</summary>
    public const int MinKeyLengthWithTail = 8;

    /// <inheritdoc />
    public async Task<Result<PaymentGatewayDetails>> Handle(ConfigurePaymentGatewayCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var secretKey = command.SecretKey?.Trim() is { Length: > 0 } key ? new ProtectedKey(secretProtector.Protect(key), Hint(key)) : null;
        var webhookSecret = command.WebhookSecret?.Trim() is { Length: > 0 } secret ? secretProtector.Protect(secret) : null;

        var result = settings.Configure(command.Provider, command.AccountId, secretKey, webhookSecret, command.IsTestMode);

        return result.IsFailure ? Result.Failure<PaymentGatewayDetails>(result.Error) : PaymentGatewayDetails.From(settings);
    }

    /// <summary>
    /// Builds a hint to recognise a key by: its prefix up to the last underscore, as in <c>live_</c> or <c>sk_test_</c>,
    /// and its last four characters.
    /// </summary>
    /// <param name="key">The key.</param>
    public static string Hint(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        // A short key shows little of itself, and a very short one nothing, so that the hint never gives it away.
        if (key.Length < ShortKeyLength)
            return key.Length < MinKeyLengthWithTail ? "…" : "…" + key[^2..];

        var underscore = key.LastIndexOf('_', MaxHintPrefixLength - 1);
        var prefix = underscore >= 0 ? key[..(underscore + 1)] : string.Empty;

        return $"{prefix}…{key[^HintTailLength..]}";
    }
}
