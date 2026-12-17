using AutoElite.Application.Common;
using AutoElite.Application.Payments.Online;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Payments;

/// <summary>One payment service, called with the number of digits after the point of the currency.</summary>
internal interface IProviderGateway
{
    /// <summary>Gets the payment service.</summary>
    PaymentProvider Provider { get; }

    /// <inheritdoc cref="IPaymentGateway.CheckAsync"/>
    Task<Result> CheckAsync(GatewayAccount account, CancellationToken cancellationToken);

    /// <inheritdoc cref="IPaymentGateway.CreatePaymentAsync"/>
    /// <param name="minorUnits">The digits after the point of the currency.</param>
    Task<Result<GatewayPayment>> CreatePaymentAsync(
        GatewayAccount account, GatewayPaymentRequest request, int minorUnits, CancellationToken cancellationToken);

    /// <inheritdoc cref="IPaymentGateway.GetPaymentAsync"/>
    Task<Result<GatewayPayment>> GetPaymentAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken);

    /// <inheritdoc cref="IPaymentGateway.RefundAsync"/>
    /// <param name="minorUnits">The digits after the point of the currency.</param>
    Task<Result<GatewayRefund>> RefundAsync(
        GatewayAccount account, GatewayRefundRequest request, int minorUnits, CancellationToken cancellationToken);

    /// <inheritdoc cref="IPaymentGateway.GetRefundAsync"/>
    Task<Result<GatewayRefund>> GetRefundAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken);

    /// <inheritdoc cref="IPaymentGateway.SendSettlementReceiptAsync"/>
    /// <param name="minorUnits">The digits after the point of the currency.</param>
    Task<Result> SendSettlementReceiptAsync(
        GatewayAccount account, GatewaySettlementRequest request, int minorUnits, CancellationToken cancellationToken);

    /// <inheritdoc cref="IPaymentGateway.ReadNotification"/>
    Result<GatewayNotification?> ReadNotification(GatewayAccount account, string body, string? signature, DateTimeOffset utcNow);
}

/// <summary>Sends each call to the payment service of the account, after checking the currency.</summary>
internal sealed class PaymentGateway(IEnumerable<IProviderGateway> providers) : IPaymentGateway
{
    private readonly Dictionary<PaymentProvider, IProviderGateway> _providers = providers.ToDictionary(provider => provider.Provider);

    /// <inheritdoc />
    public Task<Result> CheckAsync(GatewayAccount account, CancellationToken cancellationToken = default) =>
        For(account).CheckAsync(account, cancellationToken);

    /// <inheritdoc />
    public Task<Result<GatewayPayment>> CreatePaymentAsync(
        GatewayAccount account, GatewayPaymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return MinorUnits(request.Currency) is { } minorUnits
            ? For(account).CreatePaymentAsync(account, request, minorUnits, cancellationToken)
            : Task.FromResult(Result.Failure<GatewayPayment>(ApplicationErrors.PaymentService.CurrencyNotSupported));
    }

    /// <inheritdoc />
    public Task<Result<GatewayPayment>> GetPaymentAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken = default) =>
        For(account).GetPaymentAsync(account, externalId, cancellationToken);

    /// <inheritdoc />
    public Task<Result<GatewayRefund>> RefundAsync(
        GatewayAccount account, GatewayRefundRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return MinorUnits(request.Currency) is { } minorUnits
            ? For(account).RefundAsync(account, request, minorUnits, cancellationToken)
            : Task.FromResult(Result.Failure<GatewayRefund>(ApplicationErrors.PaymentService.CurrencyNotSupported));
    }

    /// <inheritdoc />
    public Task<Result<GatewayRefund>> GetRefundAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken = default) =>
        For(account).GetRefundAsync(account, externalId, cancellationToken);

    /// <inheritdoc />
    public Task<Result> SendSettlementReceiptAsync(
        GatewayAccount account, GatewaySettlementRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return MinorUnits(request.Currency) is { } minorUnits
            ? For(account).SendSettlementReceiptAsync(account, request, minorUnits, cancellationToken)
            : Task.FromResult(Result.Failure(ApplicationErrors.PaymentService.CurrencyNotSupported));
    }

    /// <inheritdoc />
    public Result<GatewayNotification?> ReadNotification(GatewayAccount account, string body, string? signature, DateTimeOffset utcNow) =>
        For(account).ReadNotification(account, body, signature, utcNow);

    private static int? MinorUnits(string currency) =>
        Currency.Create(currency) is { IsSuccess: true } found ? found.Value.MinorUnits : null;

    private IProviderGateway For(GatewayAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);

        return _providers.TryGetValue(account.Provider, out var provider)
            ? provider
            : throw new InvalidOperationException($"No adapter is registered for the payment service {account.Provider}.");
    }
}
