using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AutoElite.Application.Common;
using AutoElite.Application.Payments.Online;
using AutoElite.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AutoElite.Infrastructure.Payments;

/// <summary>
/// Talks to Stripe: a payment is a Checkout Session paid on Stripe's page, a refund goes to the payment intent of the
/// session, and notifications are signed with the webhook secret. Stripe sends no fiscal receipts.
/// </summary>
internal sealed class StripeGateway(HttpClient client, IOptions<PaymentGatewayOptions> options, ILogger<StripeGateway> logger)
    : IProviderGateway
{
    /// <summary>The longest product name the session shows.</summary>
    public const int MaxNameLength = 250;

    /// <inheritdoc />
    public PaymentProvider Provider => PaymentProvider.Stripe;

    /// <inheritdoc />
    public async Task<Result> CheckAsync(GatewayAccount account, CancellationToken cancellationToken)
    {
        var result = await SendAsync(account, HttpMethod.Get, "balance", form: null, idempotencyKey: null, cancellationToken);

        return result.IsFailure ? Result.Failure(result.Error) : Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<GatewayPayment>> CreatePaymentAsync(
        GatewayAccount account, GatewayPaymentRequest request, int minorUnits, CancellationToken cancellationToken)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("mode", "payment"),
            new("success_url", request.ReturnUrl.AbsoluteUri),
            new("cancel_url", request.ReturnUrl.AbsoluteUri),
            new("client_reference_id", request.PaymentId.ToString()),
            new("metadata[payment_id]", request.PaymentId.ToString()),
            new("payment_intent_data[metadata][payment_id]", request.PaymentId.ToString()),
            new("line_items[0][quantity]", "1"),
            new("line_items[0][price_data][currency]", request.Currency.ToLowerInvariant()),
            new("line_items[0][price_data][unit_amount]", Minor(request.Amount, minorUnits)),
            new("line_items[0][price_data][product_data][name]", GatewayHttp.Cut(request.Description, MaxNameLength))
        };
        if (!string.IsNullOrWhiteSpace(request.CustomerEmail))
            form.Add(new("customer_email", request.CustomerEmail));

        var result = await SendAsync(account, HttpMethod.Post, "checkout/sessions", form, request.PaymentId.ToString("N"), cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayPayment>(result.Error) : ReadSession(result.Value, minorUnits);
    }

    /// <inheritdoc />
    public async Task<Result<GatewayPayment>> GetPaymentAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken)
    {
        var result = await GetSessionAsync(account, externalId, cancellationToken);
        if (result.IsFailure)
            return Result.Failure<GatewayPayment>(result.Error);

        var currency = GatewayHttp.String(result.Value["currency"]) ?? string.Empty;

        return ReadSession(result.Value, MinorUnitsOf(currency));
    }

    /// <inheritdoc />
    public async Task<Result<GatewayRefund>> RefundAsync(
        GatewayAccount account, GatewayRefundRequest request, int minorUnits, CancellationToken cancellationToken)
    {
        var sessionResult = await GetSessionAsync(account, request.PaymentExternalId, cancellationToken);
        if (sessionResult.IsFailure)
            return Result.Failure<GatewayRefund>(sessionResult.Error);

        if (GatewayHttp.String(sessionResult.Value["payment_intent"]) is not { } paymentIntent)
            return Result.Failure<GatewayRefund>(GatewayHttp.Rejected("The session has no payment intent."));

        var form = new List<KeyValuePair<string, string>>
        {
            new("payment_intent", paymentIntent),
            new("amount", Minor(request.Amount, minorUnits)),
            new("reason", "requested_by_customer"),
            new("metadata[refund_id]", request.RefundId.ToString())
        };
        var result = await SendAsync(account, HttpMethod.Post, "refunds", form, request.RefundId.ToString("N"), cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayRefund>(result.Error) : ReadRefund(result.Value);
    }

    /// <inheritdoc />
    public async Task<Result<GatewayRefund>> GetRefundAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken)
    {
        var result = await SendAsync(
            account, HttpMethod.Get, "refunds/" + Uri.EscapeDataString(externalId), form: null, idempotencyKey: null, cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayRefund>(result.Error) : ReadRefund(result.Value);
    }

    /// <inheritdoc />
    public Task<Result> SendSettlementReceiptAsync(
        GatewayAccount account, GatewaySettlementRequest request, int minorUnits, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Failure(GatewayHttp.Rejected("Stripe sends no fiscal receipts.")));

    /// <inheritdoc />
    /// <remarks>
    /// The signature header holds a timestamp and one or more HMAC-SHA256 signatures of "timestamp.body" with the
    /// webhook secret; an old timestamp is refused, so that a captured notification cannot be replayed.
    /// </remarks>
    public Result<GatewayNotification?> ReadNotification(GatewayAccount account, string body, string? signature, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(body);

        if (account.WebhookSecret is not { Length: > 0 } secret || !IsSigned(secret, body, signature, utcNow))
            return Result.Failure<GatewayNotification?>(ApplicationErrors.PaymentService.InvalidNotification);

        var notice = GatewayHttp.TryParse(body);
        var type = GatewayHttp.String(notice?["type"]);
        var objectId = GatewayHttp.String(notice?["data"]?["object"]?["id"]);
        if (type is null || string.IsNullOrWhiteSpace(objectId))
            return Result.Failure<GatewayNotification?>(ApplicationErrors.PaymentService.InvalidNotification);

        GatewayNotification? found = type switch
        {
            _ when type.StartsWith("checkout.session.", StringComparison.Ordinal) => new GatewayNotification(GatewayObjectKind.Payment, objectId),
            _ when type.StartsWith("refund.", StringComparison.Ordinal) => new GatewayNotification(GatewayObjectKind.Refund, objectId),
            _ => null
        };

        return found;
    }

    private bool IsSigned(string secret, string body, string? header, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(header))
            return false;

        long? timestamp = null;
        var signatures = new List<byte[]>();
        foreach (var part in header.Split(','))
        {
            var pair = part.Split('=', 2);
            if (pair.Length != 2)
                continue;

            var (name, value) = (pair[0].Trim(), pair[1].Trim());
            if (name == "t" && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
                timestamp = seconds;
            else if (name == "v1" && TryHex(value) is { } bytes)
                signatures.Add(bytes);
        }

        if (timestamp is not { } signedAt || signatures.Count == 0)
            return false;

        var age = Math.Abs(utcNow.ToUnixTimeSeconds() - signedAt);
        if (age > options.Value.SignatureToleranceSeconds)
            return false;

        var expected = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signedAt.ToString(CultureInfo.InvariantCulture) + "." + body));

        return signatures.Exists(found => CryptographicOperations.FixedTimeEquals(found, expected));
    }

    private static byte[]? TryHex(string text)
    {
        try
        {
            return Convert.FromHexString(text);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string Minor(decimal amount, int minorUnits) =>
        GatewayHttp.Minor(amount, minorUnits).ToString(CultureInfo.InvariantCulture);

    private static int MinorUnitsOf(string currency) =>
        Currency.Create(currency.ToUpperInvariant()) is { IsSuccess: true } found ? found.Value.MinorUnits : 2;

    private static Result<GatewayPayment> ReadSession(JsonNode body, int minorUnits)
    {
        var id = GatewayHttp.String(body["id"]);
        var total = body["amount_total"] is JsonValue value && value.TryGetValue<long>(out var minor) ? minor : (long?)null;
        if (id is null || total is null)
            return Result.Failure<GatewayPayment>(ApplicationErrors.PaymentService.Unreachable);

        var state = (GatewayHttp.String(body["status"]), GatewayHttp.String(body["payment_status"])) switch
        {
            ("complete", "paid") => GatewayState.Succeeded,
            ("expired", _) => GatewayState.Canceled,
            _ => GatewayState.Pending
        };
        var url = GatewayHttp.String(body["url"]);

        return new GatewayPayment(id, state, url is null ? null : new Uri(url), GatewayHttp.FromMinor(total.Value, minorUnits));
    }

    private static Result<GatewayRefund> ReadRefund(JsonNode body)
    {
        var id = GatewayHttp.String(body["id"]);
        if (id is null)
            return Result.Failure<GatewayRefund>(ApplicationErrors.PaymentService.Unreachable);

        var state = GatewayHttp.String(body["status"]) switch
        {
            "succeeded" => GatewayState.Succeeded,
            "failed" or "canceled" => GatewayState.Canceled,
            _ => GatewayState.Pending
        };

        return new GatewayRefund(id, state, GatewayHttp.String(body["failure_reason"]));
    }

    private static string? ReadDetail(JsonNode? body) =>
        GatewayHttp.String(body?["error"]?["message"]) ?? GatewayHttp.String(body?["error"]?["code"]);

    private Task<Result<JsonNode>> GetSessionAsync(GatewayAccount account, string sessionId, CancellationToken cancellationToken) =>
        SendAsync(account, HttpMethod.Get, "checkout/sessions/" + Uri.EscapeDataString(sessionId), form: null, idempotencyKey: null, cancellationToken);

    private async Task<Result<JsonNode>> SendAsync(
        GatewayAccount account,
        HttpMethod method,
        string path,
        IReadOnlyList<KeyValuePair<string, string>>? form,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.SecretKey);
        if (idempotencyKey is not null)
            request.Headers.Add("Idempotency-Key", idempotencyKey);

        if (form is not null)
            request.Content = new FormUrlEncodedContent(form);

        return await GatewayHttp.SendAsync(client, request, ReadDetail, logger, cancellationToken);
    }
}
