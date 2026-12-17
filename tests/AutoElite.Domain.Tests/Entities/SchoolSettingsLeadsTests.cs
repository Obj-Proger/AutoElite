namespace AutoElite.Domain.Tests.Entities;

/// <summary>Tests of the rules of leads in the settings: distribution, limits and the next contact reminder.</summary>
public class SchoolSettingsLeadsTests
{
    private static readonly Currency _rub = Currency.Create("RUB").Value;
    private static readonly Guid _anna = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid _boris = new("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void CreateDefault_FirstToTakeAndEachManagerOwnLimit()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.LeadDistribution.Should().Be(LeadDistribution.FirstToTake);
        settings.LeadLimitMode.Should().Be(LeadLimitMode.PerManager);
        settings.SharedLeadLimit.Should().Be(SchoolSettings.DefaultSharedLeadLimit);
        settings.NextContactReminderLeadTime.Should().Be(TimeSpan.Zero);
        settings.LeadLimitFor(_anna, 7).Should().Be(7);
    }

    [Fact]
    public void UpdateLeads_ValidValues_AppliesThem()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdateLeads(
            LeadDistribution.RoundRobin, LeadLimitMode.SharedWithExceptions, 10, [new LeadLimitException(_anna, 15)],
            TimeSpan.FromMinutes(15));

        result.IsSuccess.Should().BeTrue();
        settings.LeadDistribution.Should().Be(LeadDistribution.RoundRobin);
        settings.LeadLimitFor(_anna, 3).Should().Be(15);
        settings.LeadLimitFor(_boris, 3).Should().Be(10);
        settings.NextContactReminderLeadTime.Should().Be(TimeSpan.FromMinutes(15));
    }

    [Theory]
    [InlineData(LeadLimitMode.None, null)]
    [InlineData(LeadLimitMode.Shared, 10)]
    [InlineData(LeadLimitMode.SharedWithExceptions, 15)]
    [InlineData(LeadLimitMode.PerManager, 3)]
    public void LeadLimitFor_EachMode_GivesItsLimit(LeadLimitMode mode, int? expected)
    {
        var settings = SchoolSettings.CreateDefault(_rub);
        settings.UpdateLeads(LeadDistribution.FirstToTake, mode, 10, [new LeadLimitException(_anna, 15)], TimeSpan.Zero);

        settings.LeadLimitFor(_anna, 3).Should().Be(expected);
    }

    [Fact]
    public void UpdateLeads_SameManagerTwice_Fails()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdateLeads(
            LeadDistribution.FirstToTake, LeadLimitMode.SharedWithExceptions, 10,
            [new LeadLimitException(_anna, 15), new LeadLimitException(_anna, 5)], TimeSpan.Zero);

        result.Error.Should().Be(DomainErrors.SchoolSettings.DuplicateLeadLimitException);
        settings.LeadLimitExceptions.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(User.MaxLeadLimit + 1)]
    public void UpdateLeads_SharedLimitOutOfRange_Fails(int limit)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.UpdateLeads(LeadDistribution.FirstToTake, LeadLimitMode.Shared, limit, [], TimeSpan.Zero)
            .Error.Should().Be(DomainErrors.User.LeadLimitOutOfRange);
    }

    [Fact]
    public void UpdateLeads_ExceptionLimitOutOfRange_Fails()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.UpdateLeads(LeadDistribution.FirstToTake, LeadLimitMode.Shared, 10, [new LeadLimitException(_anna, 0)], TimeSpan.Zero)
            .Error.Should().Be(DomainErrors.User.LeadLimitOutOfRange);
    }

    [Fact]
    public void UpdateLeads_ReminderMoreThanADayBefore_Fails()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.UpdateLeads(LeadDistribution.FirstToTake, LeadLimitMode.Shared, 10, [], TimeSpan.FromHours(25))
            .Error.Should().Be(DomainErrors.SchoolSettings.NextContactReminderOutOfRange);
    }

    [Fact]
    public void UpdateLeads_UndefinedDistribution_Fails()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.UpdateLeads((LeadDistribution)9, LeadLimitMode.Shared, 10, [], TimeSpan.Zero)
            .Error.Should().Be(DomainErrors.SchoolSettings.LeadDistributionNotDefined);
    }
}
