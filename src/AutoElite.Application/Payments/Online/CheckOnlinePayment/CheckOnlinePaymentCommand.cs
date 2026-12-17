namespace AutoElite.Application.Payments.Online.CheckOnlinePayment;

/// <summary>
/// Asks the payment service how an online payment went and records the answer, for the page the payer comes back to.
/// A student checks only payments of their own contracts.
/// </summary>
/// <param name="PaymentId">The payment.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.Student)]
public sealed record CheckOnlinePaymentCommand(Guid PaymentId) : ICommand<OnlinePaymentState>;

/// <summary>How an online payment stands.</summary>
/// <param name="PaymentId">The payment.</param>
/// <param name="ContractId">The contract of the payment.</param>
/// <param name="ContractNumber">The number of the contract.</param>
/// <param name="Amount">The amount.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
/// <param name="Status">The status: registered while the service has not settled it.</param>
/// <param name="Reason">Why it was cancelled, if it was.</param>
public sealed record OnlinePaymentState(
    Guid PaymentId, Guid ContractId, string ContractNumber, decimal Amount, string Currency, PaymentStatus Status, string? Reason);
