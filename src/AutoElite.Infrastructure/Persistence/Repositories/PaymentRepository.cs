using AutoElite.Application.Payments;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds payments; a payment has no child entities.</summary>
internal sealed class PaymentRepository(AutoEliteDbContext dbContext) : Repository<Payment>(dbContext), IPaymentRepository
{
    /// <inheritdoc />
    public Task<Payment?> GetByExternalReferenceAsync(string externalReference, CancellationToken cancellationToken = default) =>
        Aggregates.FirstOrDefaultAsync(
            payment => payment.Method == PaymentMethod.Online && payment.ExternalReference == externalReference, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payment>> GetRefundableOfContractAsync(Guid contractId, CancellationToken cancellationToken = default)
    {
        var confirmed = await Aggregates
            .Where(payment => payment.ContractId == contractId && payment.Status == PaymentStatus.Confirmed)
            .OrderByDescending(payment => payment.ConfirmedAtUtc)
            .ThenByDescending(payment => payment.Id)
            .ToListAsync(cancellationToken);

        return [.. confirmed.Where(payment => payment.RefundableAmount.IsPositive)];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payment>> GetOpenOnlineAsync(
        DateTime registeredBeforeUtc, int limit, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(payment => payment.Method == PaymentMethod.Online
                && payment.Status == PaymentStatus.Registered
                && payment.Provider != null
                && payment.ExternalReference != null
                && payment.RegisteredAtUtc < registeredBeforeUtc)
            .OrderBy(payment => payment.RegisteredAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payment>> GetAwaitingSettlementAsync(int limit, CancellationToken cancellationToken = default) =>
        await (
            from payment in Aggregates
            join contract in DbContext.Set<Contract>() on payment.ContractId equals contract.Id
            where payment.Method == PaymentMethod.Online
                && payment.Status == PaymentStatus.Confirmed
                && payment.ServiceSentReceipt
                && payment.SettlementReceiptSentAtUtc == null
                && contract.Status == ContractStatus.Completed
            orderby payment.ConfirmedAtUtc
            select payment)
            .Take(limit)
            .ToListAsync(cancellationToken);
}

/// <summary>Loads and adds refunds.</summary>
internal sealed class PaymentRefundRepository(AutoEliteDbContext dbContext) : Repository<PaymentRefund>(dbContext), IPaymentRefundRepository
{
    /// <inheritdoc />
    public Task<PaymentRefund?> GetByExternalReferenceAsync(string externalReference, CancellationToken cancellationToken = default) =>
        Aggregates.FirstOrDefaultAsync(
            refund => refund.Method == PaymentMethod.Online && refund.ExternalReference == externalReference, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PaymentRefund>> GetPendingAsync(int limit, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(refund => refund.Status == RefundStatus.Pending)
            .OrderBy(refund => refund.RequestedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);
}
