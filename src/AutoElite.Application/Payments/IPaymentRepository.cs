namespace AutoElite.Application.Payments;

/// <summary>Stores payments.</summary>
public interface IPaymentRepository : IRepository<Payment>
{
    /// <summary>Finds a payment by the identifier the payment service gave it.</summary>
    /// <param name="externalReference">The identifier.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<Payment?> GetByExternalReferenceAsync(string externalReference, CancellationToken cancellationToken = default);

    /// <summary>Loads the confirmed payments of a contract that still have money that can be returned.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The payments, the latest confirmed first.</returns>
    Task<IReadOnlyList<Payment>> GetRefundableOfContractAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Loads online payments started before a time that the payment service has not settled yet.</summary>
    /// <param name="registeredBeforeUtc">Only payments started before this time.</param>
    /// <param name="limit">The most payments to load.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Payment>> GetOpenOnlineAsync(DateTime registeredBeforeUtc, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads confirmed online payments of completed contracts that still owe the customer a receipt of full settlement:
    /// the service sent a receipt of prepayment for them, not all of the money was returned, and no settlement receipt
    /// was sent yet.
    /// </summary>
    /// <param name="limit">The most payments to load.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Payment>> GetAwaitingSettlementAsync(int limit, CancellationToken cancellationToken = default);
}

/// <summary>Stores refunds.</summary>
public interface IPaymentRefundRepository : IRepository<PaymentRefund>
{
    /// <summary>Finds a refund by the identifier the payment service gave it.</summary>
    /// <param name="externalReference">The identifier.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PaymentRefund?> GetByExternalReferenceAsync(string externalReference, CancellationToken cancellationToken = default);

    /// <summary>Loads refunds the payment service has not finished.</summary>
    /// <param name="limit">The most refunds to load.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PaymentRefund>> GetPendingAsync(int limit, CancellationToken cancellationToken = default);
}
