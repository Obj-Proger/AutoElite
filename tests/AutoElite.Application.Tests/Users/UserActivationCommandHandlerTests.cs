using AutoElite.Application.Contracts;
using AutoElite.Application.Leads;
using AutoElite.Application.Users;
using AutoElite.Application.Users.DeactivateUser;
using AutoElite.Application.Users.ReactivateUser;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Users;

public class UserActivationCommandHandlerTests
{
    private readonly UserManagementFixture _fixture = new();
    private readonly FakeContractRepository _contracts = new();
    private readonly FakeLeadRepository _leads = new();

    private Task<Result> Deactivate(Guid userId, FakeCurrentUser caller) => Deactivate(new DeactivateUserCommand(userId), caller);

    private Task<Result> Deactivate(DeactivateUserCommand command, FakeCurrentUser caller)
    {
        var staff = new StaffMembers(_fixture.Users, _fixture.Roles);

        return new DeactivateUserCommandHandler(
                _fixture.CreateManagedUsers(caller), _fixture.Roles, _contracts, _leads, new ContractCurators(staff, caller),
                new LeadManagers(staff), _fixture.RefreshTokens, caller, TestData.Clock())
            .Handle(command, TestContext.Current.CancellationToken);
    }

    private Task<Result> Reactivate(Guid userId, FakeCurrentUser caller) =>
        new ReactivateUserCommandHandler(_fixture.CreateManagedUsers(caller))
            .Handle(new ReactivateUserCommand(userId), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Deactivate_ActiveUser_DeactivatesAndEndsAllSessions()
    {
        var caller = _fixture.SeedAdministrator();
        var user = _fixture.SeedUser("ivan@example.com", null, UserRole.DrivingInstructor);
        var session = await _fixture.RefreshTokens.IssueAsync(
            SignInSessions.Session(user.Id), TestData.Now, TestTokens.Lifetime, TestContext.Current.CancellationToken);

        var result = await Deactivate(user.Id, caller);

        result.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();
        _fixture.RefreshTokens.Tokens[session.Value].IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_OwnAccount_ReturnsCannotDeactivateSelf()
    {
        var caller = _fixture.SeedAdministrator();
        _fixture.SeedUser("second-admin@example.com", null, UserRole.Administrator);

        var result = await Deactivate(caller.UserId!.Value, caller);

        result.Error.Should().Be(ApplicationErrors.Account.CannotDeactivateSelf);
    }

    [Fact]
    public async Task Deactivate_LastActiveAdministrator_ReturnsLastAdministrator()
    {
        var caller = new FakeCurrentUser
        {
            UserId = Guid.CreateVersion7(),
            Roles = new HashSet<UserRole> { UserRole.Administrator }
        };
        var onlyAdministrator = _fixture.SeedUser("admin@example.com", null, UserRole.Administrator);

        var result = await Deactivate(onlyAdministrator.Id, caller);

        result.Error.Should().Be(DomainErrors.UserRoleAssignment.LastAdministrator);
        onlyAdministrator.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_ManagerDeactivatesStudentOfOwnBranch_Deactivates()
    {
        var branchId = Guid.CreateVersion7();
        var student = _fixture.SeedUser("ivan@example.com", branchId, UserRole.Student);

        var result = await Deactivate(student.Id, TestData.Manager(branchId));

        result.IsSuccess.Should().BeTrue();
        student.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Deactivate_ManagerDeactivatesInstructor_ReturnsManagerManagesOnlyStudents()
    {
        var instructor = _fixture.SeedUser("ivan@example.com", null, UserRole.DrivingInstructor);

        var result = await Deactivate(instructor.Id, TestData.Manager(null));

        result.Error.Should().Be(ApplicationErrors.Account.ManagerManagesOnlyStudents);
        instructor.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_ManagerDeactivatesStudentOfAnotherBranch_ReturnsUserNotFound()
    {
        var student = _fixture.SeedUser("ivan@example.com", Guid.CreateVersion7(), UserRole.Student);

        var result = await Deactivate(student.Id, TestData.Manager(Guid.CreateVersion7()));

        result.Error.Should().Be(ApplicationErrors.NotFound<User>());
    }

    [Fact]
    public async Task Deactivate_AlreadyInactiveUser_ReturnsAlreadyInactive()
    {
        var caller = _fixture.SeedAdministrator();
        var user = _fixture.SeedUser("ivan@example.com", null, UserRole.Student);
        user.Deactivate(TestData.Now);

        var result = await Deactivate(user.Id, caller);

        result.Error.Should().Be(DomainErrors.User.AlreadyInactive);
    }

    // An active contract of a new student that the manager curates, and an open lead of the manager.
    private (Contract Contract, Lead Lead) SeedWorkOf(User manager)
    {
        var student = _fixture.SeedUser($"student-{_fixture.Users.Items.Count}@example.com", null, UserRole.Student);
        var course = TestData.NewCourse();
        var contract = Contract.Create(
                "AE-1", student, course, course.Price, Transmission.Manual, null, new DateOnly(2026, 2, 1),
                new DateOnly(2026, 6, 30), TestData.Now)
            .Value;
        contract.AssignCurator(manager.Id, null, TestData.Now).IsSuccess.Should().BeTrue();
        _contracts.Seed(contract);

        var lead = Lead.Create(
                "Anna", PhoneNumber.Create("+79991234567").Value, null, TestData.Item(BuiltInListItems.PhoneCall), null, null,
                null, null, TestData.Now)
            .Value;
        lead.AssignManager(manager.Id, null, TestData.Now).IsSuccess.Should().BeTrue();
        lead.StartWork(manager.Id, TestData.Now).IsSuccess.Should().BeTrue();
        _leads.Seed(lead);

        return (contract, lead);
    }

    [Fact]
    public async Task Deactivate_ManagerWithStudentsAndNobodyToTakeThem_ReturnsStudentsNotHandedOver()
    {
        var caller = _fixture.SeedAdministrator();
        var manager = _fixture.SeedUser("manager@example.com", null, UserRole.Manager);
        SeedWorkOf(manager);

        var result = await Deactivate(manager.Id, caller);

        result.Error.Should().Be(ApplicationErrors.Account.StudentsNotHandedOver);
        manager.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_ManagerHandingOver_GivesTheStudentsToOneAndReturnsTheLeadsToThePool()
    {
        var caller = _fixture.SeedAdministrator();
        var manager = _fixture.SeedUser("manager@example.com", null, UserRole.Manager);
        var successor = _fixture.SeedUser("successor@example.com", null, UserRole.Manager);
        var (contract, lead) = SeedWorkOf(manager);

        var result = await Deactivate(new DeactivateUserCommand(manager.Id, successor.Id), caller);

        result.IsSuccess.Should().BeTrue();
        manager.IsActive.Should().BeFalse();
        contract.CuratorId.Should().Be(successor.Id);
        lead.ManagerId.Should().BeNull();
        lead.Status.Should().Be(LeadStatus.New);
    }

    [Fact]
    public async Task Deactivate_ManagerHandingOverTheLeads_GivesThemToTheManagerNamed()
    {
        var caller = _fixture.SeedAdministrator();
        var manager = _fixture.SeedUser("manager@example.com", null, UserRole.Manager);
        var successor = _fixture.SeedUser("successor@example.com", null, UserRole.Manager);
        var (_, lead) = SeedWorkOf(manager);

        var result = await Deactivate(new DeactivateUserCommand(manager.Id, successor.Id, successor.Id), caller);

        result.IsSuccess.Should().BeTrue();
        lead.ManagerId.Should().Be(successor.Id);
        lead.Status.Should().Be(LeadStatus.InProgress);
    }

    [Fact]
    public async Task Deactivate_HandingOverToTheUserItself_ReturnsHandOverToSelf()
    {
        var caller = _fixture.SeedAdministrator();
        var manager = _fixture.SeedUser("manager@example.com", null, UserRole.Manager);

        var result = await Deactivate(new DeactivateUserCommand(manager.Id, manager.Id), caller);

        result.Error.Should().Be(ApplicationErrors.Account.HandOverToSelf);
    }

    [Fact]
    public async Task Reactivate_DeactivatedUser_ReactivatesIt()
    {
        var caller = _fixture.SeedAdministrator();
        var user = _fixture.SeedUser("ivan@example.com", null, UserRole.Student);
        user.Deactivate(TestData.Now);

        var result = await Reactivate(user.Id, caller);

        result.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Reactivate_ActiveUser_ReturnsAlreadyActive()
    {
        var caller = _fixture.SeedAdministrator();
        var user = _fixture.SeedUser("ivan@example.com", null, UserRole.Student);

        var result = await Reactivate(user.Id, caller);

        result.Error.Should().Be(DomainErrors.User.AlreadyActive);
    }
}
