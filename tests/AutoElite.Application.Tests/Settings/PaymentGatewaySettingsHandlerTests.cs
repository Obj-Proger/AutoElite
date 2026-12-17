using AutoElite.Application.Payments.Online;
using AutoElite.Application.Settings.PaymentGateway;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoElite.Application.Tests.Settings;

/// <summary>The settings of online payment: the service, its keys, the check, the switch and the receipts.</summary>
public class PaymentGatewaySettingsHandlerTests
{
    private readonly FakePaymentGatewaySettingsRepository _repository = new();
    private readonly FakePaymentGateway _gateway = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private PaymentGatewaySettingsProvider Provider() => new(_repository);

    private Task<Result<PaymentGatewayDetails>> Configure(
        PaymentProvider provider = PaymentProvider.YooKassa, string? accountId = "123456", string? secretKey = "test_AbCdEfGhIjKlMnOp1234",
        string? webhookSecret = null, bool isTestMode = true) =>
        new ConfigurePaymentGatewayCommandHandler(Provider(), new FakeSecretProtector())
            .Handle(new ConfigurePaymentGatewayCommand(provider, accountId, secretKey, webhookSecret, isTestMode), Ct);

    private Task<Result<PaymentGatewayDetails>> Check()
    {
        var provider = Provider();
        var online = new OnlinePayments(
            provider, new FakeSecretProtector(), _gateway, new FakeContractRepository(), new FakePaymentRepository(), new FakeUserRepository(),
            new InMemoryRepository<Course>(), TestData.Clock(), NullLogger<OnlinePayments>.Instance);

        return new CheckPaymentGatewayCommandHandler(provider, online, _gateway, TestData.Clock()).Handle(new CheckPaymentGatewayCommand(), Ct);
    }

    private Task<Result<PaymentGatewayDetails>> Enable(bool enabled = true) =>
        new SetOnlinePaymentEnabledCommandHandler(Provider()).Handle(new SetOnlinePaymentEnabledCommand(enabled), Ct);

    [Fact]
    public async Task Configure_StoresTheKeyProtectedAndShowsOnlyAHint()
    {
        var result = await Configure();

        result.Value.Provider.Should().Be(PaymentProvider.YooKassa);
        result.Value.AccountId.Should().Be("123456");
        result.Value.SecretKeyHint.Should().Be("test_…1234");
        result.Value.IsReady.Should().BeFalse();
        _repository.Settings!.ProtectedSecretKey.Should().Be("protected(test_AbCdEfGhIjKlMnOp1234)");
    }

    [Fact]
    public async Task Configure_Stripe_KeepsTheWebhookSecretProtectedAndNeedsNoAccount()
    {
        var result = await Configure(PaymentProvider.Stripe, null, "sk_live_51AbCdEfGhIjKlMn9876", "whsec_123");

        result.Value.SecretKeyHint.Should().Be("sk_live_…9876");
        result.Value.HasWebhookSecret.Should().BeTrue();
        _repository.Settings!.AccountId.Should().BeNull();
        _repository.Settings.ProtectedWebhookSecret.Should().Be("protected(whsec_123)");
    }

    [Fact]
    public async Task Configure_AgainWithoutAKey_KeepsTheKeyButAsksForANewCheck()
    {
        await Configure();
        await Check();

        var result = await Configure(isTestMode: false, secretKey: "  ");

        result.Value.SecretKeyHint.Should().Be("test_…1234");
        result.Value.CheckedAtUtc.Should().BeNull();
        result.Value.IsTestMode.Should().BeFalse();
    }

    [Fact]
    public async Task Configure_AnotherServiceWithoutAKey_IsRefused()
    {
        await Configure();

        var result = await Configure(PaymentProvider.Stripe, null, null);

        result.Error.Should().Be(DomainErrors.PaymentGatewaySettings.SecretKeyRequired);
    }

    [Theory]
    [InlineData("test_AbCdEfGhIjKlMnOp1234", "test_…1234")]
    [InlineData("sk_test_51AbCdEfGhIjKlMn", "sk_test_…KlMn")]
    [InlineData("live_AbCdEfGhIjKlMnOp9999", "live_…9999")]
    [InlineData("AbCdEfGhIjKlMnOpQr", "…OpQr")]
    [InlineData("short_key1", "…y1")]
    [InlineData("tiny", "…")]
    [InlineData("x", "…")]
    public void Hint_ShowsThePrefixAndTheEndOnly(string key, string hint)
    {
        ConfigurePaymentGatewayCommandHandler.Hint(key).Should().Be(hint);
    }

    [Fact]
    public async Task Check_TheServiceAcceptsTheKey_MarksItCheckedAndAllowsSwitchingOn()
    {
        await Configure();

        var checkResult = await Check();
        var enableResult = await Enable();

        checkResult.Value.CheckedAtUtc.Should().Be(TestData.Now);
        _gateway.Accounts.Should().ContainSingle().Which.Should().Be(
            new GatewayAccount(PaymentProvider.YooKassa, "123456", "test_AbCdEfGhIjKlMnOp1234", null, IsTestMode: true));
        enableResult.Value.IsEnabled.Should().BeTrue();
        enableResult.Value.IsReady.Should().BeTrue();
    }

    [Fact]
    public async Task Check_TheServiceRefusesTheKey_ReportsItAndKeepsItUnchecked()
    {
        await Configure();
        _gateway.FailNext = ApplicationErrors.PaymentService.InvalidCredentials;

        var result = await Check();

        result.Error.Should().Be(ApplicationErrors.PaymentService.InvalidCredentials);
        _repository.Settings!.CheckedAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task Check_NothingConfigured_ReturnsNotConfigured()
    {
        var result = await Check();

        result.Error.Should().Be(DomainErrors.PaymentGatewaySettings.NotConfigured);
        _gateway.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Enable_BeforeACheck_IsRefused()
    {
        await Configure();

        var result = await Enable();

        result.Error.Should().Be(DomainErrors.PaymentGatewaySettings.NotChecked);
    }

    [Fact]
    public async Task UpdateReceipts_KeepsTheTaxSettings()
    {
        await Configure();

        var result = await new UpdatePaymentReceiptsCommandHandler(Provider())
            .Handle(new UpdatePaymentReceiptsCommand(true, TaxSystem.Patent, VatRate.None, SendSettlementReceipts: false), Ct);

        result.Value.ReceiptsEnabled.Should().BeTrue();
        result.Value.TaxSystem.Should().Be(TaxSystem.Patent);
        result.Value.VatRate.Should().Be(VatRate.None);
        result.Value.SendSettlementReceipts.Should().BeFalse();
    }

    [Fact]
    public async Task Get_BeforeAnySetUp_ReportsNothingConfigured()
    {
        var result = await new GetPaymentGatewayQueryHandler(Provider()).Handle(new GetPaymentGatewayQuery(), Ct);

        result.Value.Provider.Should().BeNull();
        result.Value.IsReady.Should().BeFalse();
        result.Value.SendSettlementReceipts.Should().BeTrue();
    }
}
