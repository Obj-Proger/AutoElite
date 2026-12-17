using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using AutoElite.Application.Common;
using AutoElite.Application.Payments.Online;
using AutoElite.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AutoElite.Infrastructure.Payments;

/// <summary>
/// Talks to YooKassa (API v3): payments confirmed on its page, refunds, and receipts under Federal Law 54-FZ through
/// "Receipts from YooKassa", where each online payment is a full prepayment and a receipt of full settlement follows
/// once the training is provided.
/// </summary>
/// <remarks>
/// YooKassa does not sign its notifications, so a notification only names the object; its state is always read back
/// through the API with the school's key.
/// </remarks>
internal sealed class YooKassaGateway(HttpClient client, ILogger<YooKassaGateway> logger) : IProviderGateway
{
    /// <summary>The longest description of a payment YooKassa accepts.</summary>
    public const int MaxDescriptionLength = 128;

    /// <summary>The longest name of an item of a receipt YooKassa accepts.</summary>
    public const int MaxItemNameLength = 128;

    /// <summary>The longest name of a customer of a receipt YooKassa accepts.</summary>
    public const int MaxCustomerNameLength = 256;

    /// <inheritdoc />
    public PaymentProvider Provider => PaymentProvider.YooKassa;

    /// <inheritdoc />
    public async Task<Result> CheckAsync(GatewayAccount account, CancellationToken cancellationToken)
    {
        var result = await SendAsync(account, HttpMethod.Get, "me", body: null, idempotenceKey: null, cancellationToken);

        return result.IsFailure ? Result.Failure(result.Error) : Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<GatewayPayment>> CreatePaymentAsync(
        GatewayAccount account, GatewayPaymentRequest request, int minorUnits, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["amount"] = Amount(request.Amount, request.Currency, minorUnits),
            ["capture"] = true,
            ["confirmation"] = new JsonObject { ["type"] = "redirect", ["return_url"] = request.ReturnUrl.AbsoluteUri },
            ["description"] = GatewayHttp.Cut(request.Description, MaxDescriptionLength),
            ["metadata"] = new JsonObject { ["payment_id"] = request.PaymentId.ToString() }
        };
        if (request.Receipt is { } receipt)
            body["receipt"] = Receipt(receipt, request.Amount, request.Currency, minorUnits, "full_prepayment");

        var result = await SendAsync(account, HttpMethod.Post, "payments", body, request.PaymentId.ToString("N"), cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayPayment>(result.Error) : ReadPayment(result.Value);
    }

    /// <inheritdoc />
    public async Task<Result<GatewayPayment>> GetPaymentAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken)
    {
        var result = await SendAsync(
            account, HttpMethod.Get, "payments/" + Uri.EscapeDataString(externalId), body: null, idempotenceKey: null, cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayPayment>(result.Error) : ReadPayment(result.Value);
    }

    /// <inheritdoc />
    public async Task<Result<GatewayRefund>> RefundAsync(
        GatewayAccount account, GatewayRefundRequest request, int minorUnits, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["payment_id"] = request.PaymentExternalId,
            ["amount"] = Amount(request.Amount, request.Currency, minorUnits),
            ["description"] = GatewayHttp.Cut(request.Reason, MaxDescriptionLength)
        };
        if (request.Receipt is { } receipt)
            body["receipt"] = Receipt(receipt, request.Amount, request.Currency, minorUnits, "full_prepayment");

        var result = await SendAsync(account, HttpMethod.Post, "refunds", body, request.RefundId.ToString("N"), cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayRefund>(result.Error) : ReadRefund(result.Value);
    }

    /// <inheritdoc />
    public async Task<Result<GatewayRefund>> GetRefundAsync(GatewayAccount account, string externalId, CancellationToken cancellationToken)
    {
        var result = await SendAsync(
            account, HttpMethod.Get, "refunds/" + Uri.EscapeDataString(externalId), body: null, idempotenceKey: null, cancellationToken);

        return result.IsFailure ? Result.Failure<GatewayRefund>(result.Error) : ReadRefund(result.Value);
    }

    /// <inheritdoc />
    public async Task<Result> SendSettlementReceiptAsync(
        GatewayAccount account, GatewaySettlementRequest request, int minorUnits, CancellationToken cancellationToken)
    {
        var body = Receipt(request.Receipt, request.Amount, request.Currency, minorUnits, "full_payment");
        body["type"] = "payment";
        body["payment_id"] = request.PaymentExternalId;
        body["send"] = true;
        body["settlements"] = new JsonArray
        {
            new JsonObject { ["type"] = "prepayment", ["amount"] = Amount(request.Amount, request.Currency, minorUnits) }
        };

        var result = await SendAsync(account, HttpMethod.Post, "receipts", body, request.PaymentId.ToString("N") + "-settle", cancellationToken);

        return result.IsFailure ? Result.Failure(result.Error) : Result.Success();
    }

    /// <inheritdoc />
    public Result<GatewayNotification?> ReadNotification(GatewayAccount account, string body, string? signature, DateTimeOffset utcNow)
    {
        var notice = GatewayHttp.TryParse(body);
        var eventName = GatewayHttp.String(notice?["event"]);
        var objectId = GatewayHttp.String(notice?["object"]?["id"]);
        if (GatewayHttp.String(notice?["type"]) != "notification" || eventName is null || string.IsNullOrWhiteSpace(objectId))
            return Result.Failure<GatewayNotification?>(ApplicationErrors.PaymentService.InvalidNotification);

        GatewayNotification? found = eventName switch
        {
            _ when eventName.StartsWith("payment.", StringComparison.Ordinal) => new GatewayNotification(GatewayObjectKind.Payment, objectId),
            _ when eventName.StartsWith("refund.", StringComparison.Ordinal) => new GatewayNotification(GatewayObjectKind.Refund, objectId),
            _ => null
        };

        return found;
    }

    /// <summary>Maps the tax system to the code YooKassa takes.</summary>
    /// <param name="taxSystem">The tax system.</param>
    public static int TaxSystemCode(TaxSystem taxSystem) => (int)taxSystem;

    /// <summary>Maps the VAT rate to the code YooKassa takes.</summary>
    /// <param name="vatRate">The VAT rate.</param>
    /// <remarks>Check the codes against the current YooKassa reference before going live: rates change by law.</remarks>
    public static int VatCode(VatRate vatRate) =>
        vatRate switch
        {
            VatRate.None => 1,
            VatRate.Zero => 2,
            VatRate.Ten => 3,
            VatRate.Five => 7,
            VatRate.Seven => 8,
            VatRate.TwentyTwo => 11,
            _ => throw new ArgumentOutOfRangeException(nameof(vatRate), vatRate, "The VAT rate is not defined.")
        };

    private static JsonObject Amount(decimal amount, string currency, int minorUnits) =>
        new() { ["value"] = GatewayHttp.Major(amount, minorUnits), ["currency"] = currency };

    private static JsonObject Receipt(GatewayReceipt receipt, decimal amount, string currency, int minorUnits, string paymentMode)
    {
        var customer = new JsonObject { ["full_name"] = GatewayHttp.Cut(receipt.CustomerName, MaxCustomerNameLength) };
        if (!string.IsNullOrWhiteSpace(receipt.CustomerTaxNumber))
            customer["inn"] = receipt.CustomerTaxNumber;

        if (!string.IsNullOrWhiteSpace(receipt.CustomerEmail))
            customer["email"] = receipt.CustomerEmail;
        else if (receipt.CustomerPhone is { } phone && Digits(phone) is { Length: > 0 } digits)
            customer["phone"] = digits;

        return new JsonObject
        {
            ["customer"] = customer,
            ["items"] = new JsonArray
            {
                new JsonObject
                {
                    ["description"] = GatewayHttp.Cut(receipt.ItemName, MaxItemNameLength),
                    ["quantity"] = "1.00",
                    ["amount"] = Amount(amount, currency, minorUnits),
                    ["vat_code"] = VatCode(receipt.VatRate),
                    ["payment_mode"] = paymentMode,
                    ["payment_subject"] = "service"
                }
            },
            ["tax_system_code"] = TaxSystemCode(receipt.TaxSystem)
        };
    }

    private static string Digits(string phone) => new([.. phone.Where(char.IsAsciiDigit)]);

    private static Result<GatewayPayment> ReadPayment(JsonNode body)
    {
        var id = GatewayHttp.String(body["id"]);
        var amount = GatewayHttp.Decimal(body["amount"]?["value"]);
        if (id is null || amount is null)
            return Result.Failure<GatewayPayment>(ApplicationErrors.PaymentService.Unreachable);

        var state = GatewayHttp.String(body["status"]) switch
        {
            "succeeded" => GatewayState.Succeeded,
            "canceled" => GatewayState.Canceled,
            _ => GatewayState.Pending
        };
        var url = GatewayHttp.String(body["confirmation"]?["confirmation_url"]);

        return new GatewayPayment(id, state, url is null ? null : new Uri(url), amount.Value);
    }

    private static Result<GatewayRefund> ReadRefund(JsonNode body)
    {
        var id = GatewayHttp.String(body["id"]);
        if (id is null)
            return Result.Failure<GatewayRefund>(ApplicationErrors.PaymentService.Unreachable);

        var state = GatewayHttp.String(body["status"]) switch
        {
            "succeeded" => GatewayState.Succeeded,
            "canceled" => GatewayState.Canceled,
            _ => GatewayState.Pending
        };

        return new GatewayRefund(id, state, GatewayHttp.String(body["cancellation_details"]?["reason"]));
    }

    private static string? ReadDetail(JsonNode? body) =>
        GatewayHttp.String(body?["description"]) ?? GatewayHttp.String(body?["code"]);

    private async Task<Result<JsonNode>> SendAsync(
        GatewayAccount account, HttpMethod method, string path, JsonObject? body, string? idempotenceKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{account.AccountId}:{account.SecretKey}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        if (idempotenceKey is not null)
            request.Headers.Add("Idempotence-Key", idempotenceKey);

        if (body is not null)
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        return await GatewayHttp.SendAsync(client, request, ReadDetail, logger, cancellationToken);
    }
}
