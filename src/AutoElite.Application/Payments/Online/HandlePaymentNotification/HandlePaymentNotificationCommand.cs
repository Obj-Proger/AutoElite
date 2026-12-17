namespace AutoElite.Application.Payments.Online.HandlePaymentNotification;

/// <summary>
/// Takes a notification the payment service sends when a payment or a refund changes. Its content is not trusted:
/// the payment or refund it names is read again from the service before anything is recorded.
/// </summary>
/// <param name="Provider">The payment service that sent it.</param>
/// <param name="Body">The body of the request, as sent.</param>
/// <param name="Signature">The signature header, for a service that signs its notifications.</param>
[AllowAnonymousRequest]
public sealed record HandlePaymentNotificationCommand(PaymentProvider Provider, string Body, string? Signature) : ICommand;
