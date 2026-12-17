using AutoElite.Application.Leads.AssignWaitingLeads;
using AutoElite.Application.Leads.CreateLead;
using AutoElite.Application.Leads.MarkLeadContacted;
using AutoElite.Application.Leads.ScheduleLeadContact;
using AutoElite.Application.Leads.SubmitLeadRequest;
using AutoElite.Application.Settings;
using AutoElite.Application.Settings.UpdateLeadSettings;
using AutoElite.Application.Users;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Leads;

/// <summary>The queue of leads, the planned contacts, the advertisement of a request and the rules of leads.</summary>
public class LeadCrmHandlerTests
{
    private readonly LeadFixture _fixture = new();
    private readonly FakePrivacyPolicyRepository _policies = new();
    private readonly Branch _branch;

    public LeadCrmHandlerTests()
    {
        _policies.Publish();
        _branch = _fixture.SeedBranch();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<Result> Submit(SubmitLeadRequestCommand? command = null) =>
        new SubmitLeadRequestCommandHandler(
                _fixture.Leads, _fixture.Branches, _fixture.Lists, _policies, _fixture.CreateLeadQueue(), TestData.Clock())
            .Handle(command ?? new SubmitLeadRequestCommand("Anna", "+79991234567", null, null, null, _branch.Id, 1), Ct);

    private Task<Result<Guid>> Create(CreateLeadCommand command, FakeCurrentUser caller) =>
        new CreateLeadCommandHandler(
                _fixture.Leads, _fixture.Branches, _fixture.Lists, _fixture.CreateLeadManagers(), _fixture.CreateLeadQueue(),
                caller, TestData.Clock())
            .Handle(command, Ct);

    private Task<Result> AssignWaiting() =>
        new AssignWaitingLeadsCommandHandler(
                new SchoolSettingsProvider(_fixture.Settings), _fixture.Leads, _fixture.CreateLeadQueue())
            .Handle(new AssignWaitingLeadsCommand(), Ct);

    private void UseRules(LeadDistribution distribution, LeadLimitMode limitMode = LeadLimitMode.PerManager, int sharedLimit = 10)
    {
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        settings.UpdateLeads(distribution, limitMode, sharedLimit, [], TimeSpan.FromMinutes(15)).IsSuccess.Should().BeTrue();
        _fixture.Settings.Settings = settings;
    }

    // A lead the queue gave to the manager at the moment, as a lead from an earlier run.
    private void SeedQueueLead(FakeCurrentUser manager, DateTime atUtc)
    {
        var lead = _fixture.SeedLead(_branch.Id);
        lead.AssignManager(manager.UserId!.Value, null, atUtc).IsSuccess.Should().BeTrue();
        lead.ClearDomainEvents();
    }

    [Fact]
    public async Task Submit_RoundRobin_GivesTheLeadToTheManagerWhoWaitedLongest()
    {
        UseRules(LeadDistribution.RoundRobin);
        var recent = _fixture.SeedManager(_branch.Id, "recent@example.com");
        var waiting = _fixture.SeedManager(_branch.Id, "waiting@example.com");
        SeedQueueLead(recent, TestData.Now.AddHours(-1));
        SeedQueueLead(waiting, TestData.Now.AddHours(-3));

        (await Submit()).IsSuccess.Should().BeTrue();
        (await Submit()).IsSuccess.Should().BeTrue();

        var given = _fixture.Leads.Items.Skip(2).Select(lead => lead.ManagerId).ToList();
        given.Should().Equal(waiting.UserId, recent.UserId);
        _fixture.Leads.Items[2].Status.Should().Be(LeadStatus.New);
    }

    [Fact]
    public async Task Submit_RoundRobinEveryoneAtTheLimit_LeavesTheLeadWaitingUntilAPlaceFrees()
    {
        UseRules(LeadDistribution.RoundRobin, LeadLimitMode.Shared, sharedLimit: 1);
        var manager = _fixture.SeedManager(_branch.Id);
        var held = _fixture.SeedLeadInProgress(manager, _branch.Id);

        (await Submit()).IsSuccess.Should().BeTrue();
        var waiting = _fixture.Leads.Items[^1];
        waiting.ManagerId.Should().BeNull();

        held.MarkLost(_fixture.Lists.Of(BuiltInListItems.ChangedMind), null, manager.UserId, TestData.Now).IsSuccess.Should().BeTrue();
        (await AssignWaiting()).IsSuccess.Should().BeTrue();

        waiting.ManagerId.Should().Be(manager.UserId);
        waiting.Activities.Should().ContainSingle(activity => activity.Kind == LeadActivityKind.ManagerAssigned)
            .Which.ByUserId.Should().BeNull();
    }

    [Fact]
    public async Task Submit_FirstToTake_LeavesTheLeadForTheManagersToTake()
    {
        UseRules(LeadDistribution.FirstToTake);
        _fixture.SeedManager(_branch.Id);

        (await Submit()).IsSuccess.Should().BeTrue();
        (await AssignWaiting()).IsSuccess.Should().BeTrue();

        _fixture.Leads.Items.Should().ContainSingle().Which.ManagerId.Should().BeNull();
    }

    [Fact]
    public async Task Submit_FromAnAdvertisement_RecordsItsTags()
    {
        var command = new SubmitLeadRequestCommand(
            "Anna", "+79991234567", null, null, null, _branch.Id, 1, " yandex ", "cpc", "spring", "/courses/b");

        (await Submit(command)).IsSuccess.Should().BeTrue();

        var attribution = _fixture.Leads.Items.Should().ContainSingle().Which.Attribution;
        attribution.Should().NotBeNull();
        attribution!.Source.Should().Be("yandex");
        attribution.Medium.Should().Be("cpc");
        attribution.Campaign.Should().Be("spring");
        attribution.LandingPage.Should().Be("/courses/b");
    }

    [Fact]
    public async Task Create_WithAContactTime_PlansTheContactOnBehalfOfTheCaller()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var contactAt = TestData.Now.AddHours(4);

        var result = await Create(
            new CreateLeadCommand(
                "Anna", "+79991234567", null, BuiltInListItems.PhoneCall.Id, LicenseCategory.B, null, null, null, contactAt,
                "Call after work"),
            manager);

        result.IsSuccess.Should().BeTrue();
        var lead = _fixture.Leads.Items.Should().ContainSingle().Which;
        lead.NextContactAtUtc.Should().Be(contactAt);
        lead.NextContactNote.Should().Be("Call after work");
        lead.NextContactSetByUserId.Should().Be(manager.UserId);
    }

    [Fact]
    public async Task Create_ContactTimeInTheDistantPast_ReturnsOutOfRangeAndRecordsNothing()
    {
        var manager = _fixture.SeedManager(_branch.Id);

        var result = await Create(
            new CreateLeadCommand(
                "Anna", "+79991234567", null, BuiltInListItems.PhoneCall.Id, null, null, null, null, TestData.Now.AddDays(-3)),
            manager);

        result.Error.Should().Be(DomainErrors.Lead.NextContactOutOfRange);
        _fixture.Leads.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task ScheduleThenMarkContacted_ClosesThePlannedContact()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var lead = _fixture.SeedLeadInProgress(manager, _branch.Id);

        var scheduled = await new ScheduleLeadContactCommandHandler(_fixture.CreateLeadAccess(manager), manager, TestData.Clock())
            .Handle(new ScheduleLeadContactCommand(lead.Id, TestData.Now.AddDays(1), "Send the price"), Ct);
        var contacted = await new MarkLeadContactedCommandHandler(_fixture.CreateLeadAccess(manager), manager, TestData.Clock())
            .Handle(new MarkLeadContactedCommand(lead.Id), Ct);
        var again = await new MarkLeadContactedCommandHandler(_fixture.CreateLeadAccess(manager), manager, TestData.Clock())
            .Handle(new MarkLeadContactedCommand(lead.Id), Ct);

        scheduled.IsSuccess.Should().BeTrue();
        contacted.IsSuccess.Should().BeTrue();
        again.Error.Should().Be(DomainErrors.Lead.NoNextContact);
        lead.NextContactAtUtc.Should().BeNull();
        lead.Activities.Select(activity => activity.Kind).Should()
            .EndWith([LeadActivityKind.NextContactSet, LeadActivityKind.Contacted]);
    }

    [Fact]
    public async Task ScheduleContact_LeadOfAnotherBranch_ReturnsNotFound()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var lead = _fixture.SeedLead(_fixture.SeedBranch("North").Id);

        var result = await new ScheduleLeadContactCommandHandler(_fixture.CreateLeadAccess(manager), manager, TestData.Clock())
            .Handle(new ScheduleLeadContactCommand(lead.Id, TestData.Now.AddDays(1), null), Ct);

        result.Error.Code.Should().Be("Lead.NotFound");
        lead.NextContactAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task UpdateLeadSettings_ExceptionForSomeoneWhoIsNoManager_ReturnsNotAManager()
    {
        var student = TestData.NewUser("student@example.com", _branch.Id);
        _fixture.Users.Seed(student);

        var result = await new UpdateLeadSettingsCommandHandler(
                new SchoolSettingsProvider(_fixture.Settings), new StaffMembers(_fixture.Users, _fixture.Roles))
            .Handle(
                new UpdateLeadSettingsCommand(
                    LeadDistribution.RoundRobin, LeadLimitMode.SharedWithExceptions, 8, [new(student.Id, 20)], 30),
                Ct);

        result.Error.Should().Be(ApplicationErrors.Lead.NotAManager);
    }

    [Fact]
    public async Task UpdateLeadSettings_SharedWithExceptions_GivesTheExceptionItsOwnLimit()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var other = _fixture.SeedManager(_branch.Id, "other@example.com");

        var result = await new UpdateLeadSettingsCommandHandler(
                new SchoolSettingsProvider(_fixture.Settings), new StaffMembers(_fixture.Users, _fixture.Roles))
            .Handle(
                new UpdateLeadSettingsCommand(
                    LeadDistribution.RoundRobin, LeadLimitMode.SharedWithExceptions, 8, [new(manager.UserId!.Value, 20)], 30),
                Ct);

        result.IsSuccess.Should().BeTrue();
        var limits = _fixture.CreateLeadLimits();
        (await limits.ForAsync(manager.UserId!.Value, Ct)).Should().Be(20);
        (await limits.ForAsync(other.UserId!.Value, Ct)).Should().Be(8);
        _fixture.Settings.Settings!.NextContactReminderLeadTime.Should().Be(TimeSpan.FromMinutes(30));
    }
}
