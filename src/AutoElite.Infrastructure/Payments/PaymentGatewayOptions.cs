namespace AutoElite.Infrastructure.Payments;

/// <summary>
/// Where the payment services are reached. The defaults are the services' own addresses; tests and a sandbox proxy can
/// point elsewhere. The school's accounts and keys are not here: the administrator sets them in the settings.
/// </summary>
public sealed class PaymentGatewayOptions
{
    /// <summary>The name of the configuration section.</summary>
    public const string SectionName = "PaymentGateway";

    /// <summary>Gets or sets the base address of the YooKassa API, with a trailing slash.</summary>
    public Uri YooKassaBaseUrl { get; set; } = new("https://api.yookassa.ru/v3/");

    /// <summary>Gets or sets the base address of the Stripe API, with a trailing slash.</summary>
    public Uri StripeBaseUrl { get; set; } = new("https://api.stripe.com/v1/");

    /// <summary>Gets or sets how long a call may take, in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Gets or sets how old a signed notification may be, in seconds, before it is refused as a replay.</summary>
    public int SignatureToleranceSeconds { get; set; } = 300;
}
