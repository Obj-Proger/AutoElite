using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using AutoElite.Application.Common;
using AutoElite.Application.Payments.Online;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Payments;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AutoElite.Infrastructure.Tests.Payments;

public sealed class StripeGatewayTests : IDisposable
{
    private const string WebhookSecret = "whsec_test";

    private static readonly GatewayAccount _account = new(PaymentProvider.Stripe, null, "sk_test_key", WebhookSecret, IsTestMode: true);

    private static readonly Guid _paymentId = new("0193c0de-0000-7000-8000-00000000b001");

    private static readonly DateTimeOffset _now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeServiceHttp _http = new();
    private readonly HttpClient _client;
    private readonly StripeGateway _gateway;

    public StripeGatewayTests()
    {
        _client = _http.Client("https://api.stripe.com/v1/");
        _gateway = new StripeGateway(_client, Options.Create(new PaymentGatewayOptions()), NullLogger<StripeGateway>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _client.Dispose();
        _http.Dispose();
    }

    private static Dictionary<string, string> Form(string body) =>
        body.Split('&').Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => WebUtility.UrlDecode(pair[0]), pair => WebUtility.UrlDecode(pair[1]));

    private static string Sign(string body, DateTimeOffset at, string secret = WebhookSecret)
    {
        var timestamp = at.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(timestamp + "." + body));

        return $"t={timestamp},v1={Convert.ToHexStringLower(signature)}";
    }

    [Fact]
    public async Task CreatePayment_OpensACheckoutSessionInMinorUnits()
    {
        _http.Answer(HttpStatusCode.OK, """
            {"id":"cs_test_1","status":"open","payment_status":"unpaid","amount_total":150000,"currency":"eur",
             "url":"https://checkout.stripe.com/c/pay/cs_test_1"}
            """);
        var request = new GatewayPaymentRequest(
            _paymentId, 1_500m, "EUR", "Tuition, contract 2026-000009", new Uri("https://school.example/payment-return?paymentId=1"),
            "student@example.com", Receipt: null);

        var result = await _gateway.CreatePaymentAsync(_account, request, 2, Ct);

        result.Value.Should().Be(new GatewayPayment(
            "cs_test_1", GatewayState.Pending, new Uri("https://checkout.stripe.com/c/pay/cs_test_1"), 1_500m));
        var sent = _http.Requests.Should().ContainSingle().Which;
        sent.Uri.Should().Be(new Uri("https://api.stripe.com/v1/checkout/sessions"));
        sent.Authorization.Should().Be("Bearer sk_test_key");
        sent.Headers["Idempotency-Key"].Should().Be(_paymentId.ToString("N"));
        var form = Form(sent.Body);
        form["mode"].Should().Be("payment");
        form["line_items[0][price_data][currency]"].Should().Be("eur");
        form["line_items[0][price_data][unit_amount]"].Should().Be("150000");
        form["line_items[0][price_data][product_data][name]"].Should().Be("Tuition, contract 2026-000009");
        form["success_url"].Should().Be("https://school.example/payment-return?paymentId=1");
        form["customer_email"].Should().Be("student@example.com");
        form["metadata[payment_id]"].Should().Be(_paymentId.ToString());
    }

    [Fact]
    public async Task CreatePayment_InACurrencyWithoutMinorUnits_SendsWholeUnits()
    {
        _http.Answer(HttpStatusCode.OK, """{"id":"cs_1","status":"open","payment_status":"unpaid","amount_total":5000,"currency":"jpy"}""");

        var result = await _gateway.CreatePaymentAsync(
            _account, new GatewayPaymentRequest(_paymentId, 5_000m, "JPY", "Tuition", new Uri("https://school.example/r"), null, null), 0, Ct);

        result.Value.Amount.Should().Be(5_000m);
        Form(_http.Requests[0].Body)["line_items[0][price_data][unit_amount]"].Should().Be("5000");
    }

    [Theory]
    [InlineData("complete", "paid", GatewayState.Succeeded)]
    [InlineData("complete", "unpaid", GatewayState.Pending)]
    [InlineData("open", "unpaid", GatewayState.Pending)]
    [InlineData("expired", "unpaid", GatewayState.Canceled)]
    public async Task GetPayment_ReadsTheSessionState(string status, string paymentStatus, GatewayState expected)
    {
        _http.Answer(
            HttpStatusCode.OK,
            $$"""{"id":"cs_1","status":"{{status}}","payment_status":"{{paymentStatus}}","amount_total":1050,"currency":"usd"}""");

        var result = await _gateway.GetPaymentAsync(_account, "cs_1", Ct);

        result.Value.State.Should().Be(expected);
        result.Value.Amount.Should().Be(10.5m);
        _http.Requests[0].Uri.AbsolutePath.Should().Be("/v1/checkout/sessions/cs_1");
    }

    [Fact]
    public async Task Refund_RefundsThePaymentIntentOfTheSession()
    {
        var refundId = Guid.CreateVersion7();
        _http.Answer(HttpStatusCode.OK, """{"id":"cs_1","status":"complete","payment_status":"paid","amount_total":150000,"payment_intent":"pi_1"}""")
            .Answer(HttpStatusCode.OK, """{"id":"re_1","status":"pending"}""");

        var result = await _gateway.RefundAsync(
            _account, new GatewayRefundRequest(refundId, "cs_1", 500m, "EUR", "Moved away", null), 2, Ct);

        result.Value.Should().Be(new GatewayRefund("re_1", GatewayState.Pending, null));
        var sent = _http.Requests[1];
        sent.Uri.AbsolutePath.Should().Be("/v1/refunds");
        sent.Headers["Idempotency-Key"].Should().Be(refundId.ToString("N"));
        var form = Form(sent.Body);
        form["payment_intent"].Should().Be("pi_1");
        form["amount"].Should().Be("50000");
    }

    [Fact]
    public async Task Refund_OfASessionNotPaid_IsRefusedWithoutARefundCall()
    {
        _http.Answer(HttpStatusCode.OK, """{"id":"cs_1","status":"open","payment_status":"unpaid","amount_total":150000}""");

        var result = await _gateway.RefundAsync(
            _account, new GatewayRefundRequest(Guid.CreateVersion7(), "cs_1", 500m, "EUR", "Moved away", null), 2, Ct);

        result.Error.Code.Should().Be(ApplicationErrors.PaymentService.Rejected.Code);
        _http.Requests.Should().ContainSingle();
    }

    [Theory]
    [InlineData("succeeded", GatewayState.Succeeded)]
    [InlineData("failed", GatewayState.Canceled)]
    [InlineData("canceled", GatewayState.Canceled)]
    [InlineData("requires_action", GatewayState.Pending)]
    public async Task GetRefund_ReadsTheState(string status, GatewayState expected)
    {
        _http.Answer(HttpStatusCode.OK, $$"""{"id":"re_1","status":"{{status}}","failure_reason":null}""");

        var result = await _gateway.GetRefundAsync(_account, "re_1", Ct);

        result.Value.State.Should().Be(expected);
    }

    [Fact]
    public async Task SendSettlementReceipt_IsNotSupported()
    {
        var result = await _gateway.SendSettlementReceiptAsync(
            _account,
            new GatewaySettlementRequest(
                _paymentId, "cs_1", 1m, "EUR", new GatewayReceipt("A", null, null, null, "B", TaxSystem.General, VatRate.None)),
            2, Ct);

        result.Error.Code.Should().Be(ApplicationErrors.PaymentService.Rejected.Code);
        _http.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Check_ReadsTheBalance()
    {
        _http.Answer(HttpStatusCode.OK, """{"object":"balance","available":[]}""");

        var result = await _gateway.CheckAsync(_account, Ct);

        result.IsSuccess.Should().BeTrue();
        _http.Requests[0].Uri.AbsolutePath.Should().Be("/v1/balance");
    }

    [Fact]
    public void ReadNotification_SignedBySecret_NamesTheSessionOrTheRefund()
    {
        const string session = """{"id":"evt_1","type":"checkout.session.completed","data":{"object":{"id":"cs_1"}}}""";
        const string refund = """{"id":"evt_2","type":"refund.updated","data":{"object":{"id":"re_1"}}}""";
        const string other = """{"id":"evt_3","type":"customer.created","data":{"object":{"id":"cus_1"}}}""";

        _gateway.ReadNotification(_account, session, Sign(session, _now), _now).Value
            .Should().Be(new GatewayNotification(GatewayObjectKind.Payment, "cs_1"));
        _gateway.ReadNotification(_account, refund, Sign(refund, _now.AddSeconds(-60)), _now).Value
            .Should().Be(new GatewayNotification(GatewayObjectKind.Refund, "re_1"));
        _gateway.ReadNotification(_account, other, Sign(other, _now), _now).Value.Should().BeNull();
    }

    [Fact]
    public void ReadNotification_NotSignedBySecret_IsRefused()
    {
        const string body = """{"id":"evt_1","type":"checkout.session.completed","data":{"object":{"id":"cs_1"}}}""";
        var tampered = body.Replace("cs_1", "cs_2", StringComparison.Ordinal);

        string?[] headers =
        [
            null,
            "",
            "t=abc,v1=00",
            Sign(body, _now, "whsec_other"),
            Sign(body, _now.AddMinutes(-10)),
            Sign(body, _now.AddMinutes(10)),
            Sign(body, _now).Replace("v1=", "v0=", StringComparison.Ordinal)
        ];

        foreach (var header in headers)
        {
            _gateway.ReadNotification(_account, body, header, _now).Error
                .Should().Be(ApplicationErrors.PaymentService.InvalidNotification, header);
        }

        _gateway.ReadNotification(_account, tampered, Sign(body, _now), _now).Error
            .Should().Be(ApplicationErrors.PaymentService.InvalidNotification);
        _gateway.ReadNotification(_account with { WebhookSecret = null }, body, Sign(body, _now), _now).Error
            .Should().Be(ApplicationErrors.PaymentService.InvalidNotification);
    }

    [Fact]
    public void ReadNotification_WithSeveralSignatures_AcceptsOneThatMatches()
    {
        const string body = """{"id":"evt_1","type":"checkout.session.expired","data":{"object":{"id":"cs_1"}}}""";
        var good = Sign(body, _now);
        var header = good.Replace("v1=", "v1=" + new string('0', 64) + ",v1=", StringComparison.Ordinal);

        _gateway.ReadNotification(_account, body, header, _now).Value
            .Should().Be(new GatewayNotification(GatewayObjectKind.Payment, "cs_1"));
    }
}
