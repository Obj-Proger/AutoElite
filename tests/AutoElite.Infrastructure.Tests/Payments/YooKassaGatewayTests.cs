using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AutoElite.Application.Common;
using AutoElite.Application.Payments.Online;
using AutoElite.Domain.Common;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Payments;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoElite.Infrastructure.Tests.Payments;

public sealed class YooKassaGatewayTests : IDisposable
{
    private static readonly GatewayAccount _account = new(PaymentProvider.YooKassa, "123456", "test_secret", null, IsTestMode: true);

    private static readonly Guid _paymentId = new("0193c0de-0000-7000-8000-00000000a001");

    private static readonly GatewayReceipt _receipt = new(
        "Иванова Елена Петровна", null, "+7 (900) 123-45-67", "667012345678", "Обучение: Категория B", TaxSystem.SimplifiedIncome,
        VatRate.None);

    private readonly FakeServiceHttp _http = new();
    private readonly HttpClient _client;
    private readonly YooKassaGateway _gateway;

    public YooKassaGatewayTests()
    {
        _client = _http.Client("https://api.yookassa.ru/v3/");
        _gateway = new YooKassaGateway(_client, NullLogger<YooKassaGateway>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _client.Dispose();
        _http.Dispose();
    }

    [Fact]
    public async Task CreatePayment_SendsAPrepaymentWithItsReceiptAndReadsTheConfirmationPage()
    {
        _http.Answer(HttpStatusCode.OK, """
            {"id":"2d4f-yk","status":"pending","amount":{"value":"15000.00","currency":"RUB"},
             "confirmation":{"type":"redirect","confirmation_url":"https://yoomoney.ru/checkout/payments/v2/contract?orderId=2d4f-yk"}}
            """);
        var request = new GatewayPaymentRequest(
            _paymentId, 15_000m, "RUB", "Оплата по договору 2026-000009", new Uri("https://school.example/payment-return?paymentId=1"),
            "student@example.com", _receipt);

        var result = await _gateway.CreatePaymentAsync(_account, request, 2, Ct);

        result.Value.Should().Be(new GatewayPayment(
            "2d4f-yk", GatewayState.Pending, new Uri("https://yoomoney.ru/checkout/payments/v2/contract?orderId=2d4f-yk"), 15_000m));
        var sent = _http.Requests.Should().ContainSingle().Which;
        sent.Method.Should().Be(HttpMethod.Post);
        sent.Uri.Should().Be(new Uri("https://api.yookassa.ru/v3/payments"));
        sent.Authorization.Should().Be("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("123456:test_secret")));
        sent.Headers["Idempotence-Key"].Should().Be(_paymentId.ToString("N"));
        var body = JsonNode.Parse(sent.Body)!;
        ((string)body["amount"]!["value"]!).Should().Be("15000.00");
        ((string)body["amount"]!["currency"]!).Should().Be("RUB");
        ((bool)body["capture"]!).Should().BeTrue();
        ((string)body["confirmation"]!["return_url"]!).Should().Be("https://school.example/payment-return?paymentId=1");
        ((string)body["metadata"]!["payment_id"]!).Should().Be(_paymentId.ToString());
        var receipt = body["receipt"]!;
        ((string)receipt["customer"]!["full_name"]!).Should().Be("Иванова Елена Петровна");
        ((string)receipt["customer"]!["phone"]!).Should().Be("79001234567");
        ((string)receipt["customer"]!["inn"]!).Should().Be("667012345678");
        ((int)receipt["tax_system_code"]!).Should().Be(2);
        var item = receipt["items"]![0]!;
        ((string)item["payment_mode"]!).Should().Be("full_prepayment");
        ((string)item["payment_subject"]!).Should().Be("service");
        ((int)item["vat_code"]!).Should().Be(1);
        ((string)item["amount"]!["value"]!).Should().Be("15000.00");
    }

    [Fact]
    public async Task CreatePayment_WithoutReceipt_SendsNone()
    {
        _http.Answer(HttpStatusCode.OK, """{"id":"p-1","status":"pending","amount":{"value":"10.50","currency":"RUB"}}""");

        var result = await _gateway.CreatePaymentAsync(
            _account, new GatewayPaymentRequest(_paymentId, 10.5m, "RUB", "Оплата", new Uri("https://school.example/r"), null, null), 2, Ct);

        result.Value.Amount.Should().Be(10.5m);
        result.Value.ConfirmationUrl.Should().BeNull();
        JsonNode.Parse(_http.Requests[0].Body)!["receipt"].Should().BeNull();
    }

    [Theory]
    [InlineData("succeeded", GatewayState.Succeeded)]
    [InlineData("canceled", GatewayState.Canceled)]
    [InlineData("waiting_for_capture", GatewayState.Pending)]
    public async Task GetPayment_ReadsTheState(string status, GatewayState expected)
    {
        _http.Answer(HttpStatusCode.OK, $$$"""{"id":"p 1","status":"{{{status}}}","amount":{"value":"100.00","currency":"RUB"}}""");

        var result = await _gateway.GetPaymentAsync(_account, "p 1", Ct);

        result.Value.State.Should().Be(expected);
        _http.Requests[0].Uri.AbsolutePath.Should().Be("/v3/payments/p%201");
    }

    [Fact]
    public async Task Refund_SendsTheAmountTheReasonAndTheReceipt_AndReadsACancellation()
    {
        var refundId = Guid.CreateVersion7();
        _http.Answer(HttpStatusCode.OK, """{"id":"r-1","status":"canceled","cancellation_details":{"reason":"insufficient_funds"}}""");

        var result = await _gateway.RefundAsync(
            _account, new GatewayRefundRequest(refundId, "2d4f-yk", 5_000m, "RUB", "Отказ от обучения", _receipt), 2, Ct);

        result.Value.Should().Be(new GatewayRefund("r-1", GatewayState.Canceled, "insufficient_funds"));
        var sent = _http.Requests.Should().ContainSingle().Which;
        sent.Uri.AbsolutePath.Should().Be("/v3/refunds");
        sent.Headers["Idempotence-Key"].Should().Be(refundId.ToString("N"));
        var body = JsonNode.Parse(sent.Body)!;
        ((string)body["payment_id"]!).Should().Be("2d4f-yk");
        ((string)body["amount"]!["value"]!).Should().Be("5000.00");
        ((string)body["description"]!).Should().Be("Отказ от обучения");
        ((string)body["receipt"]!["items"]![0]!["payment_mode"]!).Should().Be("full_prepayment");
    }

    [Fact]
    public async Task SendSettlementReceipt_SendsAFullPaymentReceiptOffsetByThePrepayment()
    {
        _http.Answer(HttpStatusCode.OK, """{"id":"rc-1","status":"pending"}""");
        var receipt = _receipt with { CustomerEmail = "parent@example.com" };

        var result = await _gateway.SendSettlementReceiptAsync(
            _account, new GatewaySettlementRequest(_paymentId, "2d4f-yk", 15_000m, "RUB", receipt), 2, Ct);

        result.IsSuccess.Should().BeTrue();
        var sent = _http.Requests.Should().ContainSingle().Which;
        sent.Uri.AbsolutePath.Should().Be("/v3/receipts");
        sent.Headers["Idempotence-Key"].Should().Be(_paymentId.ToString("N") + "-settle");
        var body = JsonNode.Parse(sent.Body)!;
        ((string)body["type"]!).Should().Be("payment");
        ((string)body["payment_id"]!).Should().Be("2d4f-yk");
        ((bool)body["send"]!).Should().BeTrue();
        ((string)body["customer"]!["email"]!).Should().Be("parent@example.com");
        body["customer"]!["phone"].Should().BeNull("an email is enough to send the receipt");
        ((string)body["items"]![0]!["payment_mode"]!).Should().Be("full_payment");
        ((string)body["settlements"]![0]!["type"]!).Should().Be("prepayment");
        ((string)body["settlements"]![0]!["amount"]!["value"]!).Should().Be("15000.00");
    }

    [Fact]
    public async Task Check_WithWrongKeys_ReportsInvalidCredentials()
    {
        _http.Answer(HttpStatusCode.Unauthorized, """{"type":"error","code":"invalid_credentials"}""");

        var result = await _gateway.CheckAsync(_account, Ct);

        result.Error.Should().Be(ApplicationErrors.PaymentService.InvalidCredentials);
        _http.Requests[0].Uri.AbsolutePath.Should().Be("/v3/me");
    }

    [Fact]
    public async Task Calls_ThatTheServiceRefusesOrCannotAnswer_ReportWhetherTheyMayBeRepeated()
    {
        _http.Answer(HttpStatusCode.BadRequest, """{"type":"error","code":"invalid_request","description":"Amount is too small"}""")
            .Answer(HttpStatusCode.InternalServerError, "{}")
            .Answer(HttpStatusCode.TooManyRequests, "{}")
            .Unreachable();

        var refused = await _gateway.GetPaymentAsync(_account, "p-1", Ct);
        var failed = await _gateway.GetPaymentAsync(_account, "p-1", Ct);
        var busy = await _gateway.GetPaymentAsync(_account, "p-1", Ct);
        var unreachable = await _gateway.GetPaymentAsync(_account, "p-1", Ct);

        refused.Error.Code.Should().Be(ApplicationErrors.PaymentService.Rejected.Code);
        refused.Error.Type.Should().Be(ErrorType.Validation);
        refused.Error.Message.Should().Contain("Amount is too small");
        failed.Error.Should().Be(ApplicationErrors.PaymentService.Unreachable);
        busy.Error.Should().Be(ApplicationErrors.PaymentService.Unreachable);
        unreachable.Error.Should().Be(ApplicationErrors.PaymentService.Unreachable);
    }

    [Fact]
    public void ReadNotification_NamesThePaymentOrTheRefund()
    {
        var payment = _gateway.ReadNotification(
            _account, """{"type":"notification","event":"payment.succeeded","object":{"id":"2d4f-yk"}}""", null, DateTimeOffset.UtcNow);
        var refund = _gateway.ReadNotification(
            _account, """{"type":"notification","event":"refund.succeeded","object":{"id":"r-1"}}""", null, DateTimeOffset.UtcNow);
        var other = _gateway.ReadNotification(
            _account, """{"type":"notification","event":"deal.closed","object":{"id":"d-1"}}""", null, DateTimeOffset.UtcNow);
        var broken = _gateway.ReadNotification(_account, "not json", null, DateTimeOffset.UtcNow);

        payment.Value.Should().Be(new GatewayNotification(GatewayObjectKind.Payment, "2d4f-yk"));
        refund.Value.Should().Be(new GatewayNotification(GatewayObjectKind.Refund, "r-1"));
        other.Value.Should().BeNull();
        broken.Error.Should().Be(ApplicationErrors.PaymentService.InvalidNotification);
    }

    [Fact]
    public void VatCode_CoversEveryRate()
    {
        Enum.GetValues<VatRate>().Select(YooKassaGateway.VatCode).Should().OnlyHaveUniqueItems();
    }
}
