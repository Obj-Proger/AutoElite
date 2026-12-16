using AutoElite.Application.Leads.AddLeadNote;
using AutoElite.Application.Leads.MarkLeadLost;
using AutoElite.Application.Leads.ReopenLead;
using AutoElite.Application.Leads.StartLeadWork;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Leads;

public class LeadFunnelHandlerTests
{
    private readonly LeadFixture _fixture = new();
    private readonly FakeCurrentUser _manager;

    public LeadFunnelHandlerTests()
    {
        _manager = _fixture.SeedManager(null);
    }

    private Task<Result> StartWork(Guid leadId, FakeCurrentUser? caller = null)
    {
        var user = caller ?? _manager;

        return new StartLeadWorkCommandHandler(
                _fixture.CreateLeadAccess(user), _fixture.CreateLeadManagers(), _fixture.CreateLeadCapacity(user), user, TestData.Clock())
            .Handle(new StartLeadWorkCommand(leadId), TestContext.Current.CancellationToken);
    }

    private Task<Result> MarkLost(Guid leadId, Guid? reasonId = null, string? comment = null) =>
        new MarkLeadLostCommandHandler(_fixture.CreateLeadAccess(_manager), _fixture.Lists, _manager, TestData.Clock())
            .Handle(
                new MarkLeadLostCommand(leadId, reasonId ?? BuiltInListItems.NoAnswer.Id, comment),
                TestContext.Current.CancellationToken);

    private Task<Result> Reopen(Guid leadId, FakeCurrentUser? caller = null)
    {
        var user = caller ?? _manager;

        return new ReopenLeadCommandHandler(_fixture.CreateLeadAccess(user), _fixture.CreateLeadCapacity(user), user, TestData.Clock())
            .Handle(new ReopenLeadCommand(leadId), TestContext.Current.CancellationToken);
    }

    private Task<Result<Guid>> AddNote(Guid leadId, string? text) =>
        new AddLeadNoteCommandHandler(_fixture.CreateLeadAccess(_manager), _manager, TestData.Clock())
            .Handle(new AddLeadNoteCommand(leadId, text), TestContext.Current.CancellationToken);

    [Fact]
    public async Task StartWork_NewLead_MovesItInProgressByTheCaller()
    {
        var lead = _fixture.SeedLead();

        var result = await StartWork(lead.Id);

        result.IsSuccess.Should().BeTrue();
        lead.Status.Should().Be(LeadStatus.InProgress);
        var change = lead.StatusHistory[^1];
        change.FromStatus.Should().Be(LeadStatus.New);
        change.ChangedByUserId.Should().Be(_manager.UserId);
        change.ChangedAtUtc.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task StartWork_ManagerTakesOnALeadWithoutManager_BecomesItsManager()
    {
        var lead = _fixture.SeedLead();

        await StartWork(lead.Id);

        lead.ManagerId.Should().Be(_manager.UserId);
    }

    [Fact]
    public async Task StartWork_AdministratorStartsALeadWithoutManager_LeavesItWithoutManager()
    {
        var lead = _fixture.SeedLead();

        var result = await StartWork(lead.Id, TestData.Administrator());

        result.IsSuccess.Should().BeTrue();
        lead.ManagerId.Should().BeNull();
    }

    [Fact]
    public async Task StartWork_ManagerAtTheLimit_ReturnsManagerAtLimit()
    {
        _fixture.SetLeadLimit(_manager, 1);
        _fixture.SeedLeadInProgress(_manager);
        var lead = _fixture.SeedLead();

        var result = await StartWork(lead.Id);

        result.Error.Should().Be(ApplicationErrors.Lead.ManagerAtLimit);
        lead.Status.Should().Be(LeadStatus.New);
        lead.ManagerId.Should().BeNull();
    }

    [Fact]
    public async Task StartWork_ManagerBelowTheLimit_Starts()
    {
        _fixture.SetLeadLimit(_manager, 2);
        _fixture.SeedLeadInProgress(_manager);
        var lead = _fixture.SeedLead();

        var result = await StartWork(lead.Id);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task StartWork_AdministratorStartsTheLeadOfAManagerAtTheLimit_GoesBeyondIt()
    {
        _fixture.SetLeadLimit(_manager, 1);
        _fixture.SeedLeadInProgress(_manager);
        var lead = _fixture.SeedLead();
        lead.AssignManager(_manager.UserId!.Value, null, TestData.Now).IsSuccess.Should().BeTrue();

        var result = await StartWork(lead.Id, TestData.Administrator());

        result.IsSuccess.Should().BeTrue();
        lead.Status.Should().Be(LeadStatus.InProgress);
    }

    [Fact]
    public async Task StartWork_LeadAlreadyInProgress_ReturnsNotNew()
    {
        var lead = _fixture.SeedLead();
        await StartWork(lead.Id);

        var result = await StartWork(lead.Id);

        result.Error.Should().Be(DomainErrors.Lead.NotNew);
    }

    [Fact]
    public async Task StartWork_LeadOfAnotherBranch_ReturnsLeadNotFound()
    {
        var lead = _fixture.SeedLead(Guid.CreateVersion7());

        var result = await StartWork(lead.Id, TestData.Manager(Guid.CreateVersion7()));

        result.Error.Should().Be(ApplicationErrors.NotFound<Lead>());
        lead.Status.Should().Be(LeadStatus.New);
    }

    [Fact]
    public async Task MarkLost_ReasonAndComment_RecordsTheLoss()
    {
        var lead = _fixture.SeedLead();

        var result = await MarkLost(lead.Id, BuiltInListItems.TooExpensive.Id, "Found a cheaper course");

        result.IsSuccess.Should().BeTrue();
        lead.Status.Should().Be(LeadStatus.Lost);
        lead.LostReasonId.Should().Be(BuiltInListItems.TooExpensive.Id);
        lead.LostComment.Should().Be("Found a cheaper course");
        lead.StatusHistory[^1].Reason.Should().Be("Found a cheaper course");
    }

    [Fact]
    public async Task MarkLost_UnknownReason_ReturnsListItemNotFound()
    {
        var lead = _fixture.SeedLead();

        var result = await MarkLost(lead.Id, Guid.CreateVersion7());

        result.Error.Should().Be(ApplicationErrors.NotFound<ListItem>());
        lead.IsOpen.Should().BeTrue();
    }

    [Fact]
    public async Task MarkLost_ItemOfAnotherList_ReturnsLostReasonNotInList()
    {
        var lead = _fixture.SeedLead();

        var result = await MarkLost(lead.Id, BuiltInListItems.Referral.Id);

        result.Error.Should().Be(DomainErrors.Lead.LostReasonNotInList);
    }

    [Fact]
    public async Task MarkLost_HiddenReason_ReturnsLostReasonHidden()
    {
        var lead = _fixture.SeedLead();
        _fixture.Lists.Of(BuiltInListItems.NoAnswer).Hide();

        var result = await MarkLost(lead.Id, BuiltInListItems.NoAnswer.Id);

        result.Error.Should().Be(DomainErrors.Lead.LostReasonHidden);
    }

    [Fact]
    public async Task Reopen_LostLead_ReturnsItToWork()
    {
        var lead = _fixture.SeedLead();
        await MarkLost(lead.Id);

        var result = await Reopen(lead.Id);

        result.IsSuccess.Should().BeTrue();
        lead.Status.Should().Be(LeadStatus.InProgress);
        lead.LostReasonId.Should().BeNull();
        lead.LostComment.Should().BeNull();
    }

    [Fact]
    public async Task Reopen_LeadOfAManagerAtTheLimit_ReturnsManagerAtLimit()
    {
        _fixture.SetLeadLimit(_manager, 1);
        var lead = _fixture.SeedLeadInProgress(_manager);
        await MarkLost(lead.Id);
        _fixture.SeedLeadInProgress(_manager);

        var result = await Reopen(lead.Id);

        result.Error.Should().Be(ApplicationErrors.Lead.ManagerAtLimit);
        lead.Status.Should().Be(LeadStatus.Lost);
    }

    [Fact]
    public async Task Reopen_AdministratorReopensTheLeadOfAManagerAtTheLimit_GoesBeyondIt()
    {
        _fixture.SetLeadLimit(_manager, 1);
        var lead = _fixture.SeedLeadInProgress(_manager);
        await MarkLost(lead.Id);
        _fixture.SeedLeadInProgress(_manager);

        var result = await Reopen(lead.Id, TestData.Administrator());

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Reopen_OpenLead_ReturnsNotLost()
    {
        var lead = _fixture.SeedLead();

        var result = await Reopen(lead.Id);

        result.Error.Should().Be(DomainErrors.Lead.NotLost);
    }

    [Fact]
    public async Task AddNote_AnyStage_AddsItWithTheCallerAsAuthor()
    {
        var lead = _fixture.SeedLead();
        await MarkLost(lead.Id);

        var result = await AddNote(lead.Id, "Called twice");

        var note = lead.Notes.Should().ContainSingle().Which;
        note.Id.Should().Be(result.Value);
        note.Text.Should().Be("Called twice");
        note.AuthorId.Should().Be(_manager.UserId!.Value);
        note.WrittenAtUtc.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task AddNote_EmptyText_ReturnsTextEmpty()
    {
        var lead = _fixture.SeedLead();

        var result = await AddNote(lead.Id, "");

        result.Error.Should().Be(DomainErrors.LeadNote.TextEmpty);
    }
}
