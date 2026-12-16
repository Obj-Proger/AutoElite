using AutoElite.Application.Settings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.Users.Access;
using AutoElite.Application.Users.Authentication;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Users;

public class UserAccessCommandHandlerTests
{
    private readonly UserManagementFixture _fixture = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeTrustedDevices _devices = new();
    private readonly FakeSignatureAgreementRepository _agreements = new();
    private readonly FakeSchoolSettingsRepository _settings = new()
    {
        Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value)
    };

    private readonly FakeCurrentUser _administrator;
    private readonly User _manager;

    public UserAccessCommandHandlerTests()
    {
        _administrator = _fixture.SeedAdministrator();
        _manager = _fixture.SeedUser("manager@example.com", null, UserRole.Manager);
        _identity.Seed(_manager.Id, _manager.Email);
        _identity.Activate(_manager.Id, "secret-123");
    }

    private Task<Result<UserAccess>> Get(Guid userId, FakeCurrentUser? caller = null) =>
        new GetUserAccessQueryHandler(
                _fixture.CreateManagedUsers(caller ?? _administrator),
                _identity,
                _fixture.RefreshTokens,
                new SchoolSettingsProvider(_settings),
                new SignatureAgreementStatuses(_agreements),
                TestData.Clock())
            .Handle(new GetUserAccessQuery(userId), TestContext.Current.CancellationToken);

    private Task<Result> Unlock(Guid userId) =>
        new UnlockUserSignInCommandHandler(_fixture.CreateManagedUsers(_administrator), _identity)
            .Handle(new UnlockUserSignInCommand(userId), TestContext.Current.CancellationToken);

    private Task<Result> ResetTwoFactor(Guid userId) =>
        new ResetUserTwoFactorCommandHandler(_fixture.CreateManagedUsers(_administrator), _identity, _devices, TestData.Clock())
            .Handle(new ResetUserTwoFactorCommand(userId), TestContext.Current.CancellationToken);

    private Task<Result> EndSessions(Guid userId) =>
        new EndUserSessionsCommandHandler(_fixture.CreateManagedUsers(_administrator), _fixture.RefreshTokens, TestData.Clock())
            .Handle(new EndUserSessionsCommand(userId), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Get_GathersLockoutCodeSessionsAndAgreement()
    {
        var agreement = SignatureAgreement.Publish(null, "Text", TestData.Now.AddDays(-10)).Value;
        _agreements.Add(agreement);
        _agreements.Add(SignatureAgreementAcceptance.Record(_manager.Id, agreement, TestData.Now.AddDays(-2), null, null));
        await _fixture.RefreshTokens.IssueAsync(
            SignInSessions.Session(_manager.Id), TestData.Now.AddHours(-1), TestTokens.Lifetime, TestContext.Current.CancellationToken);
        await _identity.RecordFailedSignInAsync(_manager.Id, new LockoutRules(5, TimeSpan.FromMinutes(15)), TestContext.Current.CancellationToken);

        var result = await Get(_manager.Id);

        var access = result.Value;
        access.LockedUntilUtc.Should().BeNull();
        access.FailedSignIns.Should().Be(1);
        access.TwoFactorEnabled.Should().BeFalse();
        access.TwoFactorRequired.Should().BeTrue();
        access.TwoFactorSetUpAtNextSignIn.Should().BeFalse();
        access.ActiveSessions.Should().Be(1);
        access.SignatureAgreement.Should().Be(new SignatureAgreementStatus(1, TestData.Now.AddDays(-2), true));
    }

    [Fact]
    public async Task Get_RequiredUserWhoUsedTheSignInsWithoutACode_MustSetUpAtTheNextSignIn()
    {
        for (var signIn = 0; signIn <= SchoolSettings.DefaultTwoFactorGraceSignIns; signIn++)
            await _identity.CountGraceSignInAsync(_manager.Id, TestContext.Current.CancellationToken);

        var result = await Get(_manager.Id);

        result.Value.TwoFactorSetUpAtNextSignIn.Should().BeTrue();
    }

    [Fact]
    public async Task Get_ManagerAboutAStaffUser_IsRefused()
    {
        var caller = new FakeCurrentUser { UserId = Guid.CreateVersion7(), Roles = new HashSet<UserRole> { UserRole.Manager }, WorksInAllBranches = true };

        var result = await Get(_manager.Id, caller);

        result.Error.Should().Be(ApplicationErrors.Account.ManagerManagesOnlyStudents);
    }

    [Fact]
    public async Task Get_UnknownUser_ReturnsNotFound()
    {
        var result = await Get(Guid.CreateVersion7());

        result.Error.Should().Be(ApplicationErrors.NotFound<User>());
    }

    [Fact]
    public async Task Unlock_OpensSignInAndForgetsTheFailures()
    {
        _identity.Accounts[_manager.Id].IsLockedOut = true;
        _identity.Accounts[_manager.Id].LockedUntilUtc = TestData.Now.AddMinutes(5);
        _identity.Accounts[_manager.Id].FailedSignIns = 2;

        var result = await Unlock(_manager.Id);

        result.IsSuccess.Should().BeTrue();
        _identity.Accounts[_manager.Id].IsLockedOut.Should().BeFalse();
        _identity.Accounts[_manager.Id].FailedSignIns.Should().Be(0);
    }

    [Fact]
    public async Task ResetTwoFactor_TurnsItOffForgetsTheDevicesAndAsksForTheSetupAtTheNextSignIn()
    {
        _identity.EnableTwoFactor(_manager.Id);
        var device = await _devices.TrustAsync(_manager.Id, null, TestData.Now, TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        var result = await ResetTwoFactor(_manager.Id);

        result.IsSuccess.Should().BeTrue();
        _identity.Accounts[_manager.Id].TwoFactorEnabled.Should().BeFalse();
        _devices.Devices[device.Value].Forgotten.Should().BeTrue();
        (await Get(_manager.Id)).Value.TwoFactorSetUpAtNextSignIn.Should().BeTrue();
    }

    [Fact]
    public async Task ResetTwoFactor_WhenNotConnected_ReturnsTwoFactorNotEnabled()
    {
        var result = await ResetTwoFactor(_manager.Id);

        result.Error.Should().Be(ApplicationErrors.Account.TwoFactorNotEnabled);
    }

    [Fact]
    public async Task EndSessions_RevokesEverySessionOfTheUser()
    {
        await _fixture.RefreshTokens.IssueAsync(
            SignInSessions.Session(_manager.Id), TestData.Now, TestTokens.Lifetime, TestContext.Current.CancellationToken);
        await _fixture.RefreshTokens.IssueAsync(
            SignInSessions.Session(_manager.Id, "iPhone"), TestData.Now, TestTokens.Lifetime, TestContext.Current.CancellationToken);

        var result = await EndSessions(_manager.Id);

        result.IsSuccess.Should().BeTrue();
        _fixture.RefreshTokens.Tokens.Values.Should().OnlyContain(token => token.IsRevoked);
    }
}
