using AutoElite.Application.Payments.Refunds;

namespace AutoElite.Application.Payments.RefundPayment;

/// <summary>
/// Returns what is left of a confirmed payment (FR-11.3) the way it came in: an online payment back through its payment
/// service. The amount is taken off the contract's paid amount, so the debt grows back.
/// </summary>
/// <param name="PaymentId">The identifier of the payment.</param>
/// <param name="Reason">Why the money is returned. Required.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.RefundPayments)]
public sealed record RefundPaymentCommand(Guid PaymentId, string? Reason) : ICommand<RefundOutcome>;
