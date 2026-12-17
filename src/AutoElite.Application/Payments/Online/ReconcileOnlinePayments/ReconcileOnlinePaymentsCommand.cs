namespace AutoElite.Application.Payments.Online.ReconcileOnlinePayments;

/// <summary>
/// Brings online payments and refunds in line with the payment service when its notifications did not arrive, retries
/// refunds the service did not answer for, and sends the receipts of full settlement once contracts are completed.
/// </summary>
/// <remarks>A scheduled job sends it every few minutes; running it again changes nothing twice. Runs must not overlap.</remarks>
[SystemRequest]
public sealed record ReconcileOnlinePaymentsCommand : ICommand;
