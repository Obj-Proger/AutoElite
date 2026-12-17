using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>
/// A payment service in memory: it records each call, keeps the state of the payments and refunds it made, and can be
/// told to fail the next call.
/// </summary>
internal sealed class FakePaymentGateway : IPaymentGateway
{
    private int _sequence;

    public Dictionary<string, GatewayPayment> Payments { get; } = [];

    public Dictionary<string, GatewayRefund> Refunds { get; } = [];

    public List<GatewayPaymentRequest> PaymentRequests { get; } = [];

    public List<GatewayRefundRequest> RefundRequests { get; } = [];

    public List<GatewaySettlementRequest> SettlementRequests { get; } = [];

    public List<GatewayAccount> Accounts { get; } = [];

    /// <summary>Gets or sets the failure of the next call, if any.</summary>
    public Error? FailNext { get; set; }

    /// <summary>Gets or sets the state a new refund starts in.</summary>
    public GatewayState RefundState { get; set; } = GatewayState.Succeeded;

    /// <summary>Gets or sets the notification <see cref="ReadNotification"/> returns.</summary>
    public GatewayNotification? Notification { get; set; }

    public Task<Result> CheckAsync(GatewayAccount account, CancellationToken cancellationToken = default)
    {
        Accounts.Add(account);

        return Task.FromResult(TakeFailure() is { } error ? Result.Failure(error) : Result.Success());
    }

    public Task<Result<GatewayPayment>> CreatePaymentAsync(
        GatewayAccount account, GatewayPaymentRequest request, CancellationToken cancellationToken = default)
    {
        Accounts.Add(account);
        PaymentRequests.Add(request);
        if (TakeFailure() is { } error)
            return Task.FromResult(Result.Failure<GatewayPayment>(error));

        var id = $"pay-{++_sequence}";
        var payment = new GatewayPayment(id, GatewayState.Pending, new Uri($"https://pay.test/{id}"), request.Amount);
        Payments[id] = payment;

        return Task.FromResult(Result.Success(payment));
    }

    public Task<Result<GatewayPayment>> GetPaymentAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken = default) =>
        Task.FromResult(TakeFailure() is { } error ? Result.Failure<GatewayPayment>(error) : Result.Success(Payments[externalId]));

    public Task<Result<GatewayRefund>> RefundAsync(GatewayAccount account, GatewayRefundRequest request, CancellationToken cancellationToken = default)
    {
        RefundRequests.Add(request);
        if (TakeFailure() is { } error)
            return Task.FromResult(Result.Failure<GatewayRefund>(error));

        var id = $"ref-{request.RefundId:N}";
        var refund = new GatewayRefund(id, RefundState, RefundState == GatewayState.Canceled ? "insufficient_funds" : null);
        Refunds[id] = refund;

        return Task.FromResult(Result.Success(refund));
    }

    public Task<Result<GatewayRefund>> GetRefundAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken = default) =>
        Task.FromResult(TakeFailure() is { } error ? Result.Failure<GatewayRefund>(error) : Result.Success(Refunds[externalId]));

    public Task<Result> SendSettlementReceiptAsync(
        GatewayAccount account, GatewaySettlementRequest request, CancellationToken cancellationToken = default)
    {
        SettlementRequests.Add(request);

        return Task.FromResult(TakeFailure() is { } error ? Result.Failure(error) : Result.Success());
    }

    public Result<GatewayNotification?> ReadNotification(GatewayAccount account, string body, string? signature, DateTimeOffset utcNow) =>
        TakeFailure() is { } error ? Result.Failure<GatewayNotification?>(error) : Result.Success(Notification);

    /// <summary>Marks a payment made in the service as paid or cancelled, as if the payer finished on its page.</summary>
    public void Settle(string externalId, GatewayState state) => Payments[externalId] = Payments[externalId] with { State = state };

    private Error? TakeFailure()
    {
        var error = FailNext;
        FailNext = null;

        return error;
    }
}
