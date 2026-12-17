using AutoElite.Application.Chats.OfficeChats;
using AutoElite.Application.Chats.OpenOfficeChat;
using AutoElite.Application.Contracts;
using AutoElite.Application.Contracts.AssignContractCurator;
using AutoElite.Application.Contracts.ConvertLeadToContract;
using AutoElite.Application.Contracts.DrawUpContract;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Application.Tests.Contracts;

/// <summary>The curator of a contract: who it is by default, the hand-over and the office chat.</summary>
public class ContractCuratorHandlerTests
{
    private readonly ContractFixture _fixture = new();
    private readonly FakeChatRepository _chats = new();
    private readonly FakeContractQueries _contractQueries = new();
    private readonly FakeListItemRepository _lists = new();
    private readonly Branch _branch;

    public ContractCuratorHandlerTests() => _branch = _fixture.SeedBranch();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<Result<Guid>> DrawUp(Guid studentId, FakeCurrentUser caller, Guid? curatorId = null) =>
        new DrawUpContractCommandHandler(
                _fixture.CreateContractStudents(caller), _fixture.CreateContractFactory(caller),
                _fixture.CreateContractCurators(caller), _fixture.Branches, caller)
            .Handle(
                new DrawUpContractCommand(
                    studentId, _fixture.Course.Id, Transmission.Manual, ContractFixture.Start, ContractFixture.End,
                    BranchId: _branch.Id, CuratorId: curatorId),
                Ct);

    private Task<Result> Assign(Guid contractId, Guid curatorId, FakeCurrentUser caller) =>
        new AssignContractCuratorCommandHandler(
                new ContractAccess(_fixture.Contracts, caller), _fixture.CreateContractCurators(caller), caller, TestData.Clock())
            .Handle(new AssignContractCuratorCommand(contractId, curatorId), Ct);

    private Task<Result<Guid>> OpenOffice(FakeCurrentUser caller, Guid? studentId = null) =>
        new OpenOfficeChatCommandHandler(_chats, _contractQueries, caller, TestData.Clock())
            .Handle(new OpenOfficeChatCommand(studentId), Ct);

    private static FakeCurrentUser AsStudent(User student) =>
        new() { UserId = student.Id, BranchId = student.BranchId, Roles = new HashSet<UserRole> { UserRole.Student } };

    private void MakeCurrentCurator(User student, FakeCurrentUser manager) =>
        _contractQueries.Curators[student.Id] = new ContractCurator(manager.UserId!.Value, "Petrova Anna", null, null, TestData.Now);

    [Fact]
    public async Task DrawUp_ByManager_MakesTheManagerTheCurator()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var student = _fixture.SeedStudent(branchId: _branch.Id);

        var result = await DrawUp(student.Id, manager);

        result.IsSuccess.Should().BeTrue();
        var contract = _fixture.Contracts.Items.Should().ContainSingle().Which;
        contract.CuratorId.Should().Be(manager.UserId);
        contract.DomainEvents.OfType<ContractCuratorAssignedDomainEvent>().Should().ContainSingle()
            .Which.PreviousCuratorId.Should().BeNull();
    }

    [Fact]
    public async Task DrawUp_ByAdministratorWithoutCurator_LeavesNone()
    {
        var student = _fixture.SeedStudent(branchId: _branch.Id);

        (await DrawUp(student.Id, TestData.Administrator())).IsSuccess.Should().BeTrue();

        _fixture.Contracts.Items.Should().ContainSingle().Which.CuratorId.Should().BeNull();
    }

    [Fact]
    public async Task DrawUp_CuratorWhoIsNoManager_ReturnsCuratorNotAManager()
    {
        var student = _fixture.SeedStudent(branchId: _branch.Id);
        var other = _fixture.SeedStudent("other@example.com", _branch.Id);

        var result = await DrawUp(student.Id, TestData.Administrator(), other.Id);

        result.Error.Should().Be(ApplicationErrors.Contract.CuratorNotAManager);
        _fixture.Contracts.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Convert_LeadWithAManager_MakesTheLeadsManagerTheCurator()
    {
        var leadManager = _fixture.SeedManager(_branch.Id, "lead.manager@example.com");
        var lead = Lead.Create(
                "Anna", PhoneNumber.Create("+79991234567").Value, null, _lists.Of(BuiltInListItems.PhoneCall), null, null,
                _branch.Id, null, TestData.Now)
            .Value;
        lead.AssignManager(leadManager.UserId!.Value, null, TestData.Now).IsSuccess.Should().BeTrue();
        _fixture.Leads.Seed(lead);
        var caller = TestData.Administrator();

        var result = await new ConvertLeadToContractCommandHandler(
                _fixture.CreateLeadAccess(caller), _fixture.CreateContractStudents(caller), _fixture.CreateUserRegistration(),
                _fixture.CreateContractFactory(caller), _fixture.CreateContractCurators(caller), _fixture.Branches, caller,
                TestData.Clock())
            .Handle(
                new ConvertLeadToContractCommand(
                    lead.Id, null, "Petrova", "Anna", null, "anna@example.com", null, Language.Russian, _fixture.Course.Id,
                    Transmission.Manual, ContractFixture.Start, ContractFixture.End,
                    Offer: new ContractOffer(TestData.AdultBirthDate)),
                Ct);

        result.IsSuccess.Should().BeTrue();
        _fixture.Contracts.Items.Should().ContainSingle().Which.CuratorId.Should().Be(leadManager.UserId);
    }

    [Fact]
    public async Task Assign_ManagerOfAnotherBranch_ReturnsCuratorOfAnotherBranch()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var student = _fixture.SeedStudent(branchId: _branch.Id);
        var contractId = (await DrawUp(student.Id, manager)).Value;
        var outsider = _fixture.SeedManager(_fixture.SeedBranch("North").Id, "north@example.com");

        var result = await Assign(contractId, outsider.UserId!.Value, TestData.Administrator());

        result.Error.Should().Be(ApplicationErrors.Contract.CuratorOfAnotherBranch);
        _fixture.Contracts.Items.Single().CuratorId.Should().Be(manager.UserId);
    }

    [Fact]
    public async Task Assign_AnotherManager_HandsTheStudentOver()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var next = _fixture.SeedManager(_branch.Id, "next@example.com");
        var student = _fixture.SeedStudent(branchId: _branch.Id);
        var contractId = (await DrawUp(student.Id, manager)).Value;
        var admin = TestData.Administrator();

        var result = await Assign(contractId, next.UserId!.Value, admin);

        result.IsSuccess.Should().BeTrue();
        var handedOver = _fixture.Contracts.Items.Single().DomainEvents.OfType<ContractCuratorAssignedDomainEvent>().Last();
        handedOver.CuratorId.Should().Be(next.UserId!.Value);
        handedOver.PreviousCuratorId.Should().Be(manager.UserId);
        handedOver.AssignedByUserId.Should().Be(admin.UserId);
    }

    [Fact]
    public async Task OpenOffice_ByTheStudent_CreatesTheChatWithTheCuratorOnceAndReturnsItLater()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var student = _fixture.SeedStudent(branchId: _branch.Id);
        MakeCurrentCurator(student, manager);

        var first = await OpenOffice(AsStudent(student));
        var second = await OpenOffice(manager, student.Id);

        first.IsSuccess.Should().BeTrue();
        second.Value.Should().Be(first.Value);
        var chat = _chats.Items.Should().ContainSingle().Which;
        chat.Kind.Should().Be(ChatKind.Office);
        chat.CurrentMembers.Select(member => member.UserId).Should().BeEquivalentTo([student.Id, manager.UserId!.Value]);
    }

    [Fact]
    public async Task OpenOffice_ByAManagerWhoIsNotTheCurator_ReturnsNotTheCurator()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var other = _fixture.SeedManager(_branch.Id, "other@example.com");
        var student = _fixture.SeedStudent(branchId: _branch.Id);
        MakeCurrentCurator(student, manager);

        var result = await OpenOffice(other, student.Id);

        result.Error.Should().Be(ApplicationErrors.Contract.NotTheCurator);
        _chats.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task OpenOffice_StudentWithoutCurator_ReturnsNoCurator()
    {
        var student = _fixture.SeedStudent(branchId: _branch.Id);

        var result = await OpenOffice(AsStudent(student));

        result.Error.Should().Be(ApplicationErrors.Contract.NoCurator);
    }

    [Fact]
    public async Task CuratorAssigned_OpenOfficeChat_PassesToTheNewCuratorWithItsHistory()
    {
        var manager = _fixture.SeedManager(_branch.Id);
        var next = _fixture.SeedManager(_branch.Id, "next@example.com");
        var student = _fixture.SeedStudent(branchId: _branch.Id);
        MakeCurrentCurator(student, manager);
        var chatId = (await OpenOffice(AsStudent(student))).Value;
        MakeCurrentCurator(student, next);

        await new HandOverOfficeChatWhenCuratorAssignedHandler(_chats, _contractQueries).Handle(
            new ContractCuratorAssignedDomainEvent(
                Guid.CreateVersion7(), student.Id, next.UserId!.Value, manager.UserId, null, TestData.Now.AddHours(1)),
            Ct);

        var chat = _chats.Items.Single(found => found.Id == chatId);
        chat.CurrentMembers.Select(member => member.UserId).Should().BeEquivalentTo([student.Id, next.UserId!.Value]);
        chat.Members.Should().Contain(member => member.UserId == manager.UserId && member.LeftAtUtc != null);
    }
}
