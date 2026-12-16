using AutoElite.Application.Settings;
using AutoElite.Application.Settings.GetSchoolSettings;
using AutoElite.Application.Settings.GetWebsite;
using AutoElite.Application.Settings.UpdateMoneySettings;
using AutoElite.Application.Settings.UpdatePracticeSettings;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Settings;

public class SchoolSettingsHandlerTests
{
    private readonly FakeSchoolSettingsRepository _repository = new();

    private static readonly UpdatePracticeSettingsCommand _practice = new(360, [30, 1440], 20, 3);

    private static readonly UpdateMoneySettingsCommand _money = new("KZT", [PaymentMethod.Cash, PaymentMethod.BankCard]);

    private Task<Result<SchoolSettingsDetails>> Get() =>
        new GetSchoolSettingsQueryHandler(new SchoolSettingsProvider(_repository))
            .Handle(new GetSchoolSettingsQuery(), TestContext.Current.CancellationToken);

    private Task<Result> Update(UpdatePracticeSettingsCommand command) =>
        new UpdatePracticeSettingsCommandHandler(new SchoolSettingsProvider(_repository))
            .Handle(command, TestContext.Current.CancellationToken);

    private Task<Result> Update(UpdateMoneySettingsCommand command) =>
        new UpdateMoneySettingsCommandHandler(new SchoolSettingsProvider(_repository))
            .Handle(command, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Get_NoRecordYet_ReturnsTheDefaults()
    {
        var result = await Get();

        var details = result.Value;
        details.Name.Should().Be(SchoolSettings.DefaultName);
        details.DefaultCurrency.Should().Be("RUB");
        details.AcceptedPaymentMethods.Should().Equal(Enum.GetValues<PaymentMethod>());
        details.TimeZoneId.Should().Be("Europe/Moscow");
        details.QualityWindowSize.Should().Be(10);
        details.LowRatingThreshold.Should().Be(2);
        details.StudentCancellationNoticeMinutes.Should().Be(1440);
        details.LessonReminderLeadTimeMinutes.Should().Equal(1440, 120);
    }

    [Fact]
    public async Task Get_ExistingRecord_ReturnsItsValuesWithoutAddingAnother()
    {
        var settings = SchoolSettings.CreateDefault(Currency.Create("USD").Value);
        settings.UpdateProfile("Drive", null, PhoneNumber.Create("+79991234567").Value, null, "Asia/Almaty");
        _repository.Settings = settings;

        var result = await Get();

        result.Value.DefaultCurrency.Should().Be("USD");
        result.Value.Name.Should().Be("Drive");
        result.Value.Phone.Should().Be("+79991234567");
        result.Value.TimeZoneId.Should().Be("Asia/Almaty");
        _repository.AddCount.Should().Be(0);
    }

    [Fact]
    public async Task UpdatePractice_ExistingRecord_AppliesThePracticeOnly()
    {
        _repository.Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);

        var result = await Update(_practice);

        result.IsSuccess.Should().BeTrue();
        var settings = _repository.Settings!;
        settings.QualityWindowSize.Should().Be(20);
        settings.LowRatingThreshold.Should().Be(3);
        settings.StudentCancellationNotice.Should().Be(TimeSpan.FromHours(6));
        settings.LessonReminderLeadTimes.Should().Equal(TimeSpan.FromDays(1), TimeSpan.FromMinutes(30));
        settings.DefaultCurrency.Code.Should().Be("RUB");
        _repository.AddCount.Should().Be(0);
    }

    [Fact]
    public async Task UpdatePractice_NoRecordYet_CreatesItWithTheValues()
    {
        var result = await Update(_practice);

        result.IsSuccess.Should().BeTrue();
        _repository.AddCount.Should().Be(1);
        _repository.Settings!.QualityWindowSize.Should().Be(20);
    }

    [Fact]
    public async Task UpdatePractice_NoReminders_TurnsThemOff()
    {
        await Update(_practice with { LessonReminderLeadTimeMinutes = null });

        _repository.Settings!.LessonReminderLeadTimes.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdatePractice_ValueOutOfRange_ReturnsTheDomainErrorAndKeepsTheSettings()
    {
        _repository.Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);

        var result = await Update(_practice with { QualityWindowSize = 51 });

        result.Error.Should().Be(DomainErrors.SchoolSettings.QualityWindowOutOfRange);
        _repository.Settings!.QualityWindowSize.Should().Be(SchoolSettings.DefaultQualityWindowSize);
        _repository.Settings!.StudentCancellationNotice.Should().Be(SchoolSettings.DefaultStudentCancellationNotice);
    }

    [Fact]
    public async Task UpdatePractice_NegativeNotice_ReturnsCancellationNoticeOutOfRange()
    {
        var result = await Update(_practice with { StudentCancellationNoticeMinutes = -1 });

        result.Error.Should().Be(DomainErrors.SchoolSettings.CancellationNoticeOutOfRange);
    }

    [Fact]
    public async Task UpdateMoney_CurrencyAndMethods_AppliesThem()
    {
        _repository.Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);

        var result = await Update(_money);

        result.IsSuccess.Should().BeTrue();
        _repository.Settings!.DefaultCurrency.Code.Should().Be("KZT");
        _repository.Settings!.AcceptedPaymentMethods.Should().Equal(PaymentMethod.Cash, PaymentMethod.BankCard);
        _repository.Settings!.QualityWindowSize.Should().Be(SchoolSettings.DefaultQualityWindowSize);
    }

    [Theory]
    [InlineData(null, "Currency.Empty")]
    [InlineData("rubles", "Currency.InvalidFormat")]
    [InlineData("XXX", "Currency.NotSupported")]
    public void MoneyValidator_InvalidCurrency_ReportsTheCurrencyError(string? currency, string code)
    {
        var result = new UpdateMoneySettingsCommandValidator().Validate(_money with { DefaultCurrency = currency });

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be(code);
    }

    [Fact]
    public void MoneyValidator_NoOrUndefinedMethods_ReportsEach()
    {
        var validator = new UpdateMoneySettingsCommandValidator();

        validator.Validate(_money with { AcceptedPaymentMethods = [] }).Errors
            .Should().ContainSingle().Which.ErrorCode.Should().Be(DomainErrors.SchoolSettings.NoPaymentMethods.Code);
        validator.Validate(_money with { AcceptedPaymentMethods = null }).Errors
            .Should().ContainSingle().Which.ErrorCode.Should().Be(DomainErrors.SchoolSettings.NoPaymentMethods.Code);
        validator.Validate(_money with { AcceptedPaymentMethods = [(PaymentMethod)99] }).Errors
            .Should().ContainSingle().Which.ErrorCode.Should().Be(DomainErrors.SchoolSettings.PaymentMethodNotDefined.Code);
    }

    [Fact]
    public async Task GetWebsite_ReturnsTheStartPageOfTheWebClient()
    {
        var result = await new GetWebsiteQueryHandler(new FakeClientLinks())
            .Handle(new GetWebsiteQuery(), TestContext.Current.CancellationToken);

        result.Value.Address.Should().Be("https://app.test/");
    }
}
