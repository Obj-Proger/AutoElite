namespace AutoElite.Application.Payments.Online.StartOnlinePayment;

/// <summary>
/// Starts an online payment of the student's own contract: records the payment and opens it in the payment service,
/// which gives the page to pay on. The payment counts once the service reports the money received.
/// </summary>
/// <param name="ContractId">The contract to pay for.</param>
/// <param name="Amount">
/// The amount, at most the debt; by default what is left of the next part of the schedule, or the whole debt for a
/// contract without a schedule.
/// </param>
[RequireRoles(UserRole.Student)]
public sealed record StartOnlinePaymentCommand(Guid ContractId, decimal? Amount = null) : ICommand<OnlinePaymentStarted>;

/// <summary>An online payment that has started.</summary>
/// <param name="PaymentId">The payment.</param>
/// <param name="Amount">The amount.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="ConfirmationUrl">The page of the payment service where the payer pays.</param>
public sealed record OnlinePaymentStarted(Guid PaymentId, decimal Amount, string Currency, string ConfirmationUrl);
