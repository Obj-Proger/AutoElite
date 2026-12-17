using AutoElite.Application.Payments;
using AutoElite.Application.Payments.Online;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakePaymentRepository(FakeContractRepository? contracts = null) : InMemoryRepository<Payment>, IPaymentRepository
{
    public Task<Payment?> GetByExternalReferenceAsync(string externalReference, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.SingleOrDefault(payment => payment.Method == PaymentMethod.Online && payment.ExternalReference == externalReference));

    public Task<IReadOnlyList<Payment>> GetRefundableOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Payment>>(
            [
                .. Items.Where(payment => payment.ContractId == contractId && payment.RefundableAmount.IsPositive)
                    .OrderByDescending(payment => payment.ConfirmedAtUtc)
                    .ThenByDescending(payment => payment.Id)
            ]);

    public Task<IReadOnlyList<Payment>> GetOpenOnlineAsync(
        DateTime registeredBeforeUtc, int limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Payment>>(
            [
                .. Items.Where(payment => payment is { Method: PaymentMethod.Online, Status: PaymentStatus.Registered }
                        && payment.Provider is not null && payment.ExternalReference is not null
                        && payment.RegisteredAtUtc < registeredBeforeUtc)
                    .Take(limit)
            ]);

    public Task<IReadOnlyList<Payment>> GetAwaitingSettlementAsync(int limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Payment>>(
            [
                .. Items.Where(payment => payment is { Method: PaymentMethod.Online, Status: PaymentStatus.Confirmed, ServiceSentReceipt: true }
                        && payment.SettlementReceiptSentAtUtc is null
                        && contracts?.Items.SingleOrDefault(contract => contract.Id == payment.ContractId)?.Status == ContractStatus.Completed)
                    .Take(limit)
            ]);
}

internal sealed class FakePaymentRefundRepository : InMemoryRepository<PaymentRefund>, IPaymentRefundRepository
{
    public Task<PaymentRefund?> GetByExternalReferenceAsync(string externalReference, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.SingleOrDefault(refund => refund.ExternalReference == externalReference));

    public Task<IReadOnlyList<PaymentRefund>> GetPendingAsync(int limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PaymentRefund>>([.. Items.Where(refund => refund.Status == RefundStatus.Pending).Take(limit)]);
}

internal sealed class FakePaymentGatewaySettingsRepository : IPaymentGatewaySettingsRepository
{
    public PaymentGatewaySettings? Settings { get; set; }

    public Task<PaymentGatewaySettings?> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(Settings);

    public void Add(PaymentGatewaySettings settings) => Settings = settings;
}

/// <summary>Protects a key by wrapping it, so tests can see that the stored form is not the key itself.</summary>
internal sealed class FakeSecretProtector : ISecretProtector
{
    public string Protect(string secret) => $"protected({secret})";

    public string Unprotect(string protectedSecret) => protectedSecret["protected(".Length..^1];
}
