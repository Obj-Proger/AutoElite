namespace AutoElite.Domain.Tests.Entities;

public class PaymentGatewaySettingsTests
{
    private static readonly DateTime _now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);
    private static readonly ProtectedKey _key = new("protected-key", "live_…3f9a");

    private static PaymentGatewaySettings Configured()
    {
        var settings = PaymentGatewaySettings.CreateDefault();
        settings.Configure(PaymentProvider.YooKassa, "512345", _key, null, isTestMode: false).IsSuccess.Should().BeTrue();

        return settings;
    }

    [Fact]
    public void CreateDefault_IsOff()
    {
        var settings = PaymentGatewaySettings.CreateDefault();

        settings.Provider.Should().BeNull();
        settings.IsReady.Should().BeFalse();
        settings.SendSettlementReceipts.Should().BeTrue();
    }

    [Fact]
    public void Configure_YooKassaNeedsShopAndKey()
    {
        var settings = PaymentGatewaySettings.CreateDefault();

        settings.Configure(PaymentProvider.YooKassa, " ", _key, null, false).Error.Should().Be(DomainErrors.PaymentGatewaySettings.AccountIdEmpty);
        settings.Configure(PaymentProvider.YooKassa, "512345", null, null, false).Error.Should().Be(DomainErrors.PaymentGatewaySettings.SecretKeyRequired);
        settings.Configure((PaymentProvider)7, "512345", _key, null, false).Error.Should().Be(DomainErrors.PaymentGatewaySettings.ProviderNotDefined);
    }

    [Fact]
    public void Enable_NeedsCheckedConnection()
    {
        var settings = Configured();

        settings.SetEnabled(true).Error.Should().Be(DomainErrors.PaymentGatewaySettings.NotChecked);
        settings.MarkChecked(_now).IsSuccess.Should().BeTrue();
        settings.SetEnabled(true).IsSuccess.Should().BeTrue();

        settings.IsReady.Should().BeTrue();
        settings.SecretKeyHint.Should().Be("live_…3f9a");
    }

    [Fact]
    public void Configure_KeepingKeyButChangingMode_NeedsNewCheck()
    {
        var settings = Configured();
        settings.MarkChecked(_now);
        settings.SetEnabled(true);

        settings.Configure(PaymentProvider.YooKassa, "512345", null, null, isTestMode: true).IsSuccess.Should().BeTrue();

        settings.ProtectedSecretKey.Should().Be("protected-key");
        settings.CheckedAtUtc.Should().BeNull();
        settings.IsReady.Should().BeFalse();
    }

    [Fact]
    public void Configure_Unchanged_KeepsCheck()
    {
        var settings = Configured();
        settings.MarkChecked(_now);

        settings.Configure(PaymentProvider.YooKassa, "512345", null, null, isTestMode: false);

        settings.CheckedAtUtc.Should().Be(_now);
    }

    [Fact]
    public void Configure_Stripe_NeedsNewKeyAndDropsReceipts()
    {
        var settings = Configured();
        settings.UpdateReceipts(true, TaxSystem.SimplifiedIncome, VatRate.None, true).IsSuccess.Should().BeTrue();

        settings.Configure(PaymentProvider.Stripe, null, null, null, false).Error.Should().Be(DomainErrors.PaymentGatewaySettings.SecretKeyRequired);
        settings.Configure(PaymentProvider.Stripe, "ignored", new ProtectedKey("sk", "sk_live_…9a1b"), "whsec", false).IsSuccess.Should().BeTrue();

        settings.AccountId.Should().BeNull();
        settings.ProtectedWebhookSecret.Should().Be("whsec");
        settings.ReceiptsEnabled.Should().BeFalse();
        settings.SendsReceipts.Should().BeFalse();
    }

    [Fact]
    public void UpdateReceipts_NeedsYooKassaTaxAndVat()
    {
        var settings = PaymentGatewaySettings.CreateDefault();
        settings.UpdateReceipts(true, TaxSystem.General, VatRate.None, true).Error.Should().Be(DomainErrors.PaymentGatewaySettings.ReceiptsNotSupported);

        settings = Configured();
        settings.UpdateReceipts(true, null, VatRate.None, true).Error.Should().Be(DomainErrors.PaymentGatewaySettings.ReceiptDetailsMissing);
        settings.UpdateReceipts(true, (TaxSystem)4, VatRate.None, true).Error.Should().Be(DomainErrors.PaymentGatewaySettings.TaxSystemNotDefined);
        settings.UpdateReceipts(true, TaxSystem.General, VatRate.TwentyTwo, false).IsSuccess.Should().BeTrue();

        settings.SendsReceipts.Should().BeTrue();
        settings.SendSettlementReceipts.Should().BeFalse();
    }
}
