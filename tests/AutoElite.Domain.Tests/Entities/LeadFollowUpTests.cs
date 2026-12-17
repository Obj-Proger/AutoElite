namespace AutoElite.Domain.Tests.Entities;

/// <summary>Tests of the follow-up of a lead: its next contact, journal, return to the pool and advertisement.</summary>
public class LeadFollowUpTests
{
    private static readonly DateTime _now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);
    private static readonly PhoneNumber _phone = PhoneNumber.Create("+79991234567").Value;
    private static readonly Guid _managerId = new("33333333-3333-3333-3333-333333333333");
    private static readonly Guid _otherManagerId = new("44444444-4444-4444-4444-444444444444");
    private static readonly ListItem _website = ListItem.FromBuiltIn(BuiltInListItems.Website);
    private static readonly ListItem _schedule = ListItem.FromBuiltIn(BuiltInListItems.ScheduleMismatch);

    private static Lead CreateLead() =>
        Lead.Create("Anna", _phone, null, _website, LicenseCategory.B, null, null, null, _now).Value;

    [Fact]
    public void ScheduleNextContact_OpenLead_KeepsTheContactAndJournalsIt()
    {
        var lead = CreateLead();
        var at = _now.AddDays(1);

        var result = lead.ScheduleNextContact(at, "  Talk about the instalments  ", _managerId, _now);

        result.IsSuccess.Should().BeTrue();
        lead.NextContactAtUtc.Should().Be(at);
        lead.NextContactNote.Should().Be("Talk about the instalments");
        lead.NextContactSetByUserId.Should().Be(_managerId);
        lead.Activities.Should().ContainSingle(activity =>
            activity.Kind == LeadActivityKind.NextContactSet && activity.ContactAtUtc == at && activity.ByUserId == _managerId);
    }

    [Fact]
    public void ScheduleNextContact_Again_ClearsTheSentReminder()
    {
        var lead = CreateLead();
        lead.ScheduleNextContact(_now.AddHours(1), null, _managerId, _now);
        lead.MarkNextContactReminded(_now.AddHours(1));

        lead.ScheduleNextContact(_now.AddDays(2), null, _managerId, _now);

        lead.NextContactRemindedAtUtc.Should().BeNull();
        lead.NextContactAtUtc.Should().Be(_now.AddDays(2));
    }

    [Theory]
    [InlineData(-25)]
    [InlineData(24 * 367)]
    public void ScheduleNextContact_TooFarFromNow_Fails(int hours)
    {
        var lead = CreateLead();

        var result = lead.ScheduleNextContact(_now.AddHours(hours), null, _managerId, _now);

        result.Error.Should().Be(DomainErrors.Lead.NextContactOutOfRange);
        lead.NextContactAtUtc.Should().BeNull();
    }

    [Fact]
    public void ScheduleNextContact_SetOfflineAnHourAgo_IsAccepted()
    {
        var lead = CreateLead();

        lead.ScheduleNextContact(_now.AddHours(-1), null, _managerId, _now).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ScheduleNextContact_NoteTooLong_Fails()
    {
        var lead = CreateLead();

        var result = lead.ScheduleNextContact(_now.AddDays(1), new string('a', Lead.MaxNextContactNoteLength + 1), _managerId, _now);

        result.Error.Should().Be(DomainErrors.Lead.NextContactNoteTooLong);
    }

    [Fact]
    public void ScheduleNextContact_ClosedLead_Fails()
    {
        var lead = CreateLead();
        lead.MarkLost(_schedule, null, _managerId, _now);

        lead.ScheduleNextContact(_now.AddDays(1), null, _managerId, _now).Error.Should().Be(DomainErrors.Lead.NotOpen);
    }

    [Fact]
    public void MarkContacted_PlannedContact_ClosesItAndKeepsThePlanInTheJournal()
    {
        var lead = CreateLead();
        var at = _now.AddHours(3);
        lead.ScheduleNextContact(at, "Call back", _managerId, _now);

        var result = lead.MarkContacted(_managerId, _now.AddHours(3));

        result.IsSuccess.Should().BeTrue();
        lead.NextContactAtUtc.Should().BeNull();
        lead.NextContactNote.Should().BeNull();
        lead.Activities.Should().Contain(activity =>
            activity.Kind == LeadActivityKind.Contacted && activity.ContactAtUtc == at && activity.Text == "Call back");
    }

    [Fact]
    public void MarkContacted_NothingPlanned_Fails()
    {
        CreateLead().MarkContacted(_managerId, _now).Error.Should().Be(DomainErrors.Lead.NoNextContact);
    }

    [Fact]
    public void RemoveNextContact_PlannedContact_RemovesItWithAJournalEntry()
    {
        var lead = CreateLead();
        lead.ScheduleNextContact(_now.AddHours(3), null, _managerId, _now);

        lead.RemoveNextContact(_managerId, _now).IsSuccess.Should().BeTrue();

        lead.NextContactAtUtc.Should().BeNull();
        lead.Activities.Should().Contain(activity => activity.Kind == LeadActivityKind.NextContactRemoved);
    }

    [Fact]
    public void MarkLost_PlannedContact_DropsIt()
    {
        var lead = CreateLead();
        lead.ScheduleNextContact(_now.AddHours(3), null, _managerId, _now);

        lead.MarkLost(_schedule, null, _managerId, _now);

        lead.NextContactAtUtc.Should().BeNull();
        lead.LostReasonId.Should().Be(BuiltInListItems.ScheduleMismatch.Id);
    }

    [Fact]
    public void MarkConverted_PlannedContact_DropsIt()
    {
        var lead = CreateLead();
        lead.ScheduleNextContact(_now.AddHours(3), null, _managerId, _now);

        lead.MarkConverted(Guid.CreateVersion7(), _managerId, _now);

        lead.NextContactAtUtc.Should().BeNull();
    }

    [Fact]
    public void MarkNextContactReminded_NothingPlanned_KeepsNoMark()
    {
        var lead = CreateLead();

        lead.MarkNextContactReminded(_now);

        lead.NextContactRemindedAtUtc.Should().BeNull();
    }

    [Fact]
    public void AssignManager_ByTheQueue_JournalsAnAssignmentWithoutAPerson()
    {
        var lead = CreateLead();

        lead.AssignManager(_managerId, null, _now);

        lead.Activities.Should().ContainSingle(activity =>
            activity.Kind == LeadActivityKind.ManagerAssigned && activity.ManagerId == _managerId && activity.ByUserId == null);
    }

    [Fact]
    public void ReturnToPool_LeadInProgress_MakesItNewWithoutAManager()
    {
        var lead = CreateLead();
        lead.AssignManager(_managerId, _managerId, _now);
        lead.StartWork(_managerId, _now);

        var result = lead.ReturnToPool(_otherManagerId, _now);

        result.IsSuccess.Should().BeTrue();
        lead.Status.Should().Be(LeadStatus.New);
        lead.ManagerId.Should().BeNull();
        lead.StatusHistory[^1].FromStatus.Should().Be(LeadStatus.InProgress);
        lead.Activities[^1].Kind.Should().Be(LeadActivityKind.ReturnedToPool);
    }

    [Fact]
    public void ReturnToPool_ClosedLead_Fails()
    {
        var lead = CreateLead();
        lead.MarkConverted(Guid.CreateVersion7(), _managerId, _now);

        lead.ReturnToPool(null, _now).Error.Should().Be(DomainErrors.Lead.NotOpen);
    }

    [Fact]
    public void RecordAttribution_Tags_KeepsThem()
    {
        var lead = CreateLead();

        lead.RecordAttribution(LeadAttribution.Create("yandex", "cpc", "vesna-2027", "/courses"));

        lead.Attribution!.Source.Should().Be("yandex");
        lead.Attribution.Campaign.Should().Be("vesna-2027");
        lead.Attribution.LandingPage.Should().Be("/courses");
    }

    [Fact]
    public void LeadAttribution_NoTags_IsNull()
    {
        LeadAttribution.Create(" ", null, "", "/courses").Should().BeNull();
    }

    [Fact]
    public void LeadAttribution_LongTag_IsCut()
    {
        var attribution = LeadAttribution.Create(new string('x', 300), null, null, null);

        attribution!.Source.Should().HaveLength(LeadAttribution.MaxTagLength);
    }
}
