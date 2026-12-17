using AutoElite.Application.Leads.RemindLeadContacts;
using AutoElite.Application.Settings;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Notifications;

/// <summary>The reminders of planned contacts with leads.</summary>
public class LeadContactReminderTests
{
    private readonly NotificationFixture _fixture = new();
    private readonly FakeLeadRepository _leads = new();
    private readonly FakeListItemRepository _lists = new();

    public LeadContactReminderTests()
    {
        // The managers are reminded a quarter of an hour ahead.
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        settings.UpdateLeads(LeadDistribution.FirstToTake, LeadLimitMode.PerManager, 10, [], TimeSpan.FromMinutes(15))
            .IsSuccess.Should().BeTrue();
        _fixture.Settings.Settings = settings;
    }

    private Task<Result> Remind() =>
        new RemindLeadContactsCommandHandler(
                new SchoolSettingsProvider(_fixture.Settings), _leads, _fixture.CreateLocalTimes(), _fixture.CreateNotifier(),
                TestData.Clock())
            .Handle(new RemindLeadContactsCommand(), TestContext.Current.CancellationToken);

    private Lead SeedLead(Guid managerId, DateTime contactAtUtc, string? note)
    {
        var lead = Lead.Create(
                "Anna", PhoneNumber.Create("+79991234567").Value, null, _lists.Of(BuiltInListItems.PhoneCall), null, null,
                _fixture.Branch.Id, null, TestData.Now.AddDays(-1))
            .Value;
        lead.AssignManager(managerId, null, TestData.Now.AddDays(-1)).IsSuccess.Should().BeTrue();
        lead.ScheduleNextContact(contactAtUtc, note, managerId, TestData.Now.AddDays(-1)).IsSuccess.Should().BeTrue();
        _leads.Seed(lead);

        return lead;
    }

    [Fact]
    public async Task Remind_ContactWithinTheLeadTime_NotifiesTheManagerOnceInTheBranchTime()
    {
        var manager = _fixture.SeedManager("manager@example.com", _fixture.Branch.Id);
        var lead = SeedLead(manager.Id, TestData.Now.AddMinutes(10), "Send the price");

        (await Remind()).IsSuccess.Should().BeTrue();
        (await Remind()).IsSuccess.Should().BeTrue();

        var reminder = _fixture.Of(manager.Id).Should().ContainSingle().Which;
        reminder.Type.Should().Be(NotificationType.LeadContactDue);
        reminder.Title.Should().Be("Пора связаться");
        reminder.Body.Should().Be("Anna, 1 марта в 13:10. Send the price");
        lead.NextContactRemindedAtUtc.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task Remind_ContactBeyondTheLeadTime_WaitsAndWithoutNoteEndsWithTheTime()
    {
        var manager = _fixture.SeedManager("manager@example.com", _fixture.Branch.Id);
        SeedLead(manager.Id, TestData.Now.AddMinutes(40), null);
        var soon = SeedLead(manager.Id, TestData.Now.AddMinutes(5), null);

        (await Remind()).IsSuccess.Should().BeTrue();

        _fixture.Of(manager.Id).Should().ContainSingle().Which.Body.Should().Be("Anna, 1 марта в 13:05.");
        soon.NextContactRemindedAtUtc.Should().NotBeNull();
    }
}
