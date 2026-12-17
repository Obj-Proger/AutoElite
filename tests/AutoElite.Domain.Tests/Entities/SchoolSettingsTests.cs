namespace AutoElite.Domain.Tests.Entities;

public class SchoolSettingsTests
{
    private static readonly Currency _rub = Currency.Create("RUB").Value;
    private static readonly Currency _kzt = Currency.Create("KZT").Value;
    private static readonly TimeSpan[] _reminders = [TimeSpan.FromHours(2), TimeSpan.FromDays(1)];

    private static Result UpdatePractice(
        SchoolSettings settings,
        int qualityWindowSize = 10,
        int lowRatingThreshold = 2,
        TimeSpan? studentCancellationNotice = null,
        TimeSpan[]? lessonReminderLeadTimes = null) =>
        settings.UpdatePractice(
            studentCancellationNotice ?? TimeSpan.FromHours(12),
            lessonReminderLeadTimes ?? _reminders,
            qualityWindowSize,
            lowRatingThreshold);

    private static Result UpdateTimeZone(SchoolSettings settings, string? timeZoneId) =>
        settings.UpdateProfile(settings.Name, settings.Description, settings.Phone, settings.Email, timeZoneId);

    [Fact]
    public void CreateDefault_ReturnsTheDefaultValues()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.Id.Should().NotBe(Guid.Empty);
        settings.DefaultCurrency.Should().Be(_rub);
        settings.TimeZoneId.Should().Be("Europe/Moscow");
        settings.QualityWindowSize.Should().Be(10);
        settings.LowRatingThreshold.Should().Be(2);
        settings.StudentCancellationNotice.Should().Be(TimeSpan.FromHours(24));
        settings.LessonReminderLeadTimes.Should().Equal(TimeSpan.FromHours(24), TimeSpan.FromHours(2));
        settings.AcceptedPaymentMethods.Should().Equal(Enum.GetValues<PaymentMethod>());
    }

    [Fact]
    public void UpdatePractice_ValidValues_ReplacesThePracticeOnly()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdatePractice(TimeSpan.FromHours(6), [TimeSpan.FromMinutes(30)], 20, 3);

        result.IsSuccess.Should().BeTrue();
        settings.QualityWindowSize.Should().Be(20);
        settings.LowRatingThreshold.Should().Be(3);
        settings.StudentCancellationNotice.Should().Be(TimeSpan.FromHours(6));
        settings.LessonReminderLeadTimes.Should().Equal(TimeSpan.FromMinutes(30));
        settings.DefaultCurrency.Should().Be(_rub);
        settings.TimeZoneId.Should().Be(SchoolSettings.DefaultTimeZoneId);
    }

    [Fact]
    public void UpdateMoney_CurrencyAndMethods_ReplacesThemInTheOrderOfTheMethods()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdateMoney(_kzt, [PaymentMethod.BankTransfer, PaymentMethod.Cash, PaymentMethod.Cash]);

        result.IsSuccess.Should().BeTrue();
        settings.DefaultCurrency.Should().Be(_kzt);
        settings.AcceptedPaymentMethods.Should().Equal(PaymentMethod.Cash, PaymentMethod.BankTransfer);
        settings.Accepts(PaymentMethod.Cash).Should().BeTrue();
        settings.Accepts(PaymentMethod.Online).Should().BeFalse();
        settings.QualityWindowSize.Should().Be(SchoolSettings.DefaultQualityWindowSize);
    }

    [Fact]
    public void UpdateMoney_NoMethods_ReturnsNoPaymentMethodsAndKeepsTheSettings()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdateMoney(_kzt, []);

        result.Error.Should().Be(DomainErrors.SchoolSettings.NoPaymentMethods);
        settings.DefaultCurrency.Should().Be(_rub);
        settings.AcceptedPaymentMethods.Should().HaveCount(4);
    }

    [Fact]
    public void UpdateMoney_UndefinedMethod_ReturnsPaymentMethodNotDefined()
    {
        var result = SchoolSettings.CreateDefault(_rub).UpdateMoney(_kzt, [PaymentMethod.Cash, (PaymentMethod)99]);

        result.Error.Should().Be(DomainErrors.SchoolSettings.PaymentMethodNotDefined);
    }

    [Fact]
    public void UpdatePractice_RemindersInAnyOrder_StoresThemLongestFirst()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        UpdatePractice(settings, lessonReminderLeadTimes: [TimeSpan.FromMinutes(15), TimeSpan.FromDays(7), TimeSpan.FromHours(3)]);

        settings.LessonReminderLeadTimes.Should().Equal(TimeSpan.FromDays(7), TimeSpan.FromHours(3), TimeSpan.FromMinutes(15));
    }

    [Fact]
    public void UpdatePractice_NoReminders_TurnsRemindersOff()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdatePractice(settings, lessonReminderLeadTimes: []);

        result.IsSuccess.Should().BeTrue();
        settings.LessonReminderLeadTimes.Should().BeEmpty();
    }

    [Fact]
    public void UpdateProfile_TimeZoneWithSpaces_StoresItTrimmed()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        UpdateTimeZone(settings, "  Asia/Yekaterinburg ");

        settings.TimeZoneId.Should().Be("Asia/Yekaterinburg");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void UpdateProfile_EmptyTimeZone_ReturnsTimeZoneEmptyErrorAndKeepsSettings(string? timeZoneId)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdateTimeZone(settings, timeZoneId);

        result.Error.Should().Be(DomainErrors.SchoolSettings.TimeZoneEmpty);
        settings.TimeZoneId.Should().Be(SchoolSettings.DefaultTimeZoneId);
    }

    [Theory]
    [InlineData("Mars/Olympus")]
    [InlineData("Russian Standard Time")]
    public void UpdateProfile_UnknownOrWindowsTimeZone_ReturnsTimeZoneUnknownError(string timeZoneId)
    {
        var result = UpdateTimeZone(SchoolSettings.CreateDefault(_rub), timeZoneId);

        result.Error.Should().Be(DomainErrors.SchoolSettings.TimeZoneUnknown);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public void UpdatePractice_QualityWindowAtBoundary_Succeeds(int window)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdatePractice(settings, qualityWindowSize: window);

        result.IsSuccess.Should().BeTrue();
        settings.QualityWindowSize.Should().Be(window);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void UpdatePractice_QualityWindowOutOfRange_ReturnsErrorAndKeepsSettings(int window)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdatePractice(settings, qualityWindowSize: window);

        result.Error.Should().Be(DomainErrors.SchoolSettings.QualityWindowOutOfRange);
        settings.QualityWindowSize.Should().Be(SchoolSettings.DefaultQualityWindowSize);
        settings.DefaultCurrency.Should().Be(_rub);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void UpdatePractice_LowRatingThresholdOutOfRange_ReturnsLowRatingThresholdOutOfRangeError(int threshold)
    {
        var result = UpdatePractice(SchoolSettings.CreateDefault(_rub), lowRatingThreshold: threshold);

        result.Error.Should().Be(DomainErrors.SchoolSettings.LowRatingThresholdOutOfRange);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(72)]
    public void UpdatePractice_CancellationNoticeAtBoundary_Succeeds(int hours)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdatePractice(settings, studentCancellationNotice: TimeSpan.FromHours(hours));

        result.IsSuccess.Should().BeTrue();
        settings.StudentCancellationNotice.Should().Be(TimeSpan.FromHours(hours));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(73)]
    public void UpdatePractice_CancellationNoticeOutOfRange_ReturnsCancellationNoticeOutOfRangeError(int hours)
    {
        var result = UpdatePractice(SchoolSettings.CreateDefault(_rub), studentCancellationNotice: TimeSpan.FromHours(hours));

        result.Error.Should().Be(DomainErrors.SchoolSettings.CancellationNoticeOutOfRange);
    }

    [Fact]
    public void UpdatePractice_MoreThanThreeReminders_ReturnsTooManyRemindersError()
    {
        var leadTimes = new[] { TimeSpan.FromHours(1), TimeSpan.FromHours(2), TimeSpan.FromHours(3), TimeSpan.FromHours(4) };

        var result = UpdatePractice(SchoolSettings.CreateDefault(_rub), lessonReminderLeadTimes: leadTimes);

        result.Error.Should().Be(DomainErrors.SchoolSettings.TooManyReminders);
    }

    [Theory]
    [InlineData(14)]
    [InlineData(10081)]
    public void UpdatePractice_ReminderLeadTimeOutOfRange_ReturnsReminderLeadTimeOutOfRangeError(int minutes)
    {
        var result = UpdatePractice(SchoolSettings.CreateDefault(_rub), lessonReminderLeadTimes: [TimeSpan.FromMinutes(minutes)]);

        result.Error.Should().Be(DomainErrors.SchoolSettings.ReminderLeadTimeOutOfRange);
    }

    [Fact]
    public void UpdatePractice_RepeatedReminder_ReturnsDuplicateReminderErrorAndKeepsReminders()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdatePractice(settings, lessonReminderLeadTimes: [TimeSpan.FromHours(2), TimeSpan.FromMinutes(120)]);

        result.Error.Should().Be(DomainErrors.SchoolSettings.DuplicateReminder);
        settings.LessonReminderLeadTimes.Should().Equal(TimeSpan.FromHours(24), TimeSpan.FromHours(2));
    }

    [Fact]
    public void CreateDefault_HasTheDefaultNameAndNoProfile()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.Name.Should().Be(SchoolSettings.DefaultName);
        settings.Description.Should().BeNull();
        settings.Phone.Should().BeNull();
        settings.Email.Should().BeNull();
    }

    [Fact]
    public void UpdateProfile_ValidValues_ReplacesTheProfileTrimmed()
    {
        var settings = SchoolSettings.CreateDefault(_rub);
        var phone = PhoneNumber.Create("+79991234567").Value;
        var email = Email.Create("info@example.com").Value;

        var result = settings.UpdateProfile("  Drive  ", "  We teach  ", phone, email, "Asia/Almaty");

        result.IsSuccess.Should().BeTrue();
        settings.Name.Should().Be("Drive");
        settings.Description.Should().Be("We teach");
        settings.Phone.Should().Be(phone);
        settings.Email.Should().Be(email);
        settings.TimeZoneId.Should().Be("Asia/Almaty");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void UpdateProfile_EmptyName_ReturnsNameEmptyAndChangesNothing(string? name)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdateProfile(name, "We teach", null, null, "Asia/Almaty");

        result.Error.Should().Be(DomainErrors.SchoolSettings.NameEmpty);
        settings.Name.Should().Be(SchoolSettings.DefaultName);
        settings.Description.Should().BeNull();
        settings.TimeZoneId.Should().Be(SchoolSettings.DefaultTimeZoneId);
    }

    [Fact]
    public void UpdateProfile_TooLongNameOrDescription_ReturnsTheirErrors()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var nameResult = settings.UpdateProfile(new string('a', SchoolSettings.MaxNameLength + 1), null, null, null, "Asia/Almaty");
        var descriptionResult = settings.UpdateProfile(
            "Drive", new string('a', SchoolSettings.MaxDescriptionLength + 1), null, null, "Asia/Almaty");

        nameResult.Error.Should().Be(DomainErrors.SchoolSettings.NameTooLong);
        descriptionResult.Error.Should().Be(DomainErrors.SchoolSettings.DescriptionTooLong);
    }
}

public class SchoolSettingsPaymentScheduleTests
{
    [Fact]
    public void UpdatePaymentSchedule_ValidValues_Updates()
    {
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        settings.PaymentReminderDaysBefore.Should().Be(3);

        settings.UpdatePaymentSchedule(BuiltInScheduleTemplates.ThreeParts.Id, 0, false, false).IsSuccess.Should().BeTrue();

        settings.DefaultScheduleTemplateId.Should().Be(BuiltInScheduleTemplates.ThreeParts.Id);
        settings.PaymentReminderDaysBefore.Should().Be(0);
        settings.RemindOnDueDate.Should().BeFalse();
        settings.NotifyCuratorOfOverdue.Should().BeFalse();
    }

    [Fact]
    public void UpdatePaymentSchedule_InvalidValues_Fail()
    {
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);

        settings.UpdatePaymentSchedule(Guid.Empty, 3, true, true).Error.Should().Be(DomainErrors.SchoolSettings.ScheduleTemplateIdEmpty);
        settings.UpdatePaymentSchedule(null, 31, true, true).Error.Should().Be(DomainErrors.SchoolSettings.PaymentReminderOutOfRange);
    }
}
