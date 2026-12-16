using AutoElite.Application.Settings;
using AutoElite.Application.Users.TwoFactor;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Users;

public class TwoFactorCommandHandlerTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakeUserRoleRepository _roles = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeTrustedDevices _devices = new();
    private readonly FakeSchoolSettingsRepository _settings = new()
    {
        Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value)
    };

    private readonly User _user;
    private readonly FakeCurrentUser _caller;

    public TwoFactorCommandHandlerTests()
    {
        _user = TestData.NewUser("ivan@example.com");
        _users.Seed(_user);
        _roles.Seed(_user.Id, UserRole.Student);
        _identity.Seed(_user.Id, _user.Email);
        _identity.Activate(_user.Id, "secret-123");
        _caller = new FakeCurrentUser { UserId = _user.Id, Roles = new HashSet<UserRole> { UserRole.Student } };
    }

    private SchoolSettingsProvider Provider => new(_settings);

    private Task<Result<TwoFactorSetupKey>> Start() =>
        new StartTwoFactorSetupCommandHandler(_identity, _users, Provider, _caller)
            .Handle(new StartTwoFactorSetupCommand(), TestContext.Current.CancellationToken);

    private Task<Result<RecoveryCodes>> Enable(string code) =>
        new EnableTwoFactorCommandHandler(_identity, _caller)
            .Handle(new EnableTwoFactorCommand(code), TestContext.Current.CancellationToken);

    private Task<Result<RecoveryCodes>> Renew(string code) =>
        new RenewRecoveryCodesCommandHandler(_identity, _caller)
            .Handle(new RenewRecoveryCodesCommand(code), TestContext.Current.CancellationToken);

    private Task<Result> Disable(string code) =>
        new DisableTwoFactorCommandHandler(_identity, _devices, _roles, Provider, _caller, TestData.Clock())
            .Handle(new DisableTwoFactorCommand(code), TestContext.Current.CancellationToken);

    private Task<Result<TwoFactorStatus>> Status(FakeCurrentUser? caller = null) =>
        new GetMyTwoFactorQueryHandler(_identity, _roles, Provider, caller ?? _caller)
            .Handle(new GetMyTwoFactorQuery(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Start_GivesTheKeyAndALinkForTheAppNamedAfterTheSchool()
    {
        var result = await Start();

        result.Value.Key.Should().Be(_identity.Accounts[_user.Id].AuthenticatorKey);
        result.Value.AuthenticatorUri.Should().Be(
            $"otpauth://totp/AutoElite:ivan%40example.com?secret={result.Value.Key}&issuer=AutoElite&algorithm=SHA1&digits=6&period=30");
    }

    [Fact]
    public async Task Start_WhenAlreadyConnected_ReturnsTwoFactorAlreadyEnabled()
    {
        _identity.EnableTwoFactor(_user.Id);

        var result = await Start();

        result.Error.Should().Be(ApplicationErrors.Account.TwoFactorAlreadyEnabled);
    }

    [Fact]
    public async Task Enable_RightCode_ConnectsTheAppAndGivesTenRecoveryCodes()
    {
        await Start();

        var result = await Enable(FakeIdentityService.AppCode);

        result.Value.Codes.Should().HaveCount(10).And.OnlyHaveUniqueItems();
        _identity.Accounts[_user.Id].TwoFactorEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Enable_WrongCode_ReturnsCodeInvalidAndLeavesItOff()
    {
        await Start();

        var result = await Enable("000000");

        result.Error.Should().Be(ApplicationErrors.Account.CodeInvalid);
        _identity.Accounts[_user.Id].TwoFactorEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task Enable_WhenAlreadyConnected_ReturnsTwoFactorAlreadyEnabled()
    {
        _identity.EnableTwoFactor(_user.Id);

        var result = await Enable(FakeIdentityService.AppCode);

        result.Error.Should().Be(ApplicationErrors.Account.TwoFactorAlreadyEnabled);
    }

    [Fact]
    public async Task Renew_RightCode_ReplacesTheRecoveryCodes()
    {
        var old = _identity.EnableTwoFactor(_user.Id);

        var result = await Renew(FakeIdentityService.AppCode);

        result.Value.Codes.Should().HaveCount(10).And.NotIntersectWith(old);
    }

    [Fact]
    public async Task Renew_RecoveryCodeInsteadOfTheAppCode_ReturnsCodeInvalid()
    {
        var codes = _identity.EnableTwoFactor(_user.Id);

        var result = await Renew(codes[0]);

        result.Error.Should().Be(ApplicationErrors.Account.CodeInvalid);
    }

    [Fact]
    public async Task Renew_WhenNotConnected_ReturnsTwoFactorNotEnabled()
    {
        var result = await Renew(FakeIdentityService.AppCode);

        result.Error.Should().Be(ApplicationErrors.Account.TwoFactorNotEnabled);
    }

    [Fact]
    public async Task Disable_RightCodeWhenNotRequired_TurnsItOffAndForgetsTheDevices()
    {
        _identity.EnableTwoFactor(_user.Id);
        var device = await _devices.TrustAsync(_user.Id, null, TestData.Now, TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        var result = await Disable(FakeIdentityService.AppCode);

        result.IsSuccess.Should().BeTrue();
        _identity.Accounts[_user.Id].TwoFactorEnabled.Should().BeFalse();
        _devices.Devices[device.Value].Forgotten.Should().BeTrue();
    }

    [Fact]
    public async Task Disable_WhenTheRoleRequiresIt_ReturnsTwoFactorRequired()
    {
        _roles.Seed(_user.Id, UserRole.Manager);
        _identity.EnableTwoFactor(_user.Id);

        var result = await Disable(FakeIdentityService.AppCode);

        result.Error.Should().Be(ApplicationErrors.Account.TwoFactorRequired);
        _identity.Accounts[_user.Id].TwoFactorEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Disable_WrongCode_ReturnsCodeInvalid()
    {
        _identity.EnableTwoFactor(_user.Id);

        var result = await Disable("000000");

        result.Error.Should().Be(ApplicationErrors.Account.CodeInvalid);
    }

    [Fact]
    public async Task Disable_WhenNotConnected_ReturnsTwoFactorNotEnabled()
    {
        var result = await Disable(FakeIdentityService.AppCode);

        result.Error.Should().Be(ApplicationErrors.Account.TwoFactorNotEnabled);
    }

    [Fact]
    public async Task Status_RequiredAndNotConnected_CountsTheSignInsLeft()
    {
        _roles.Seed(_user.Id, UserRole.Manager);
        await _identity.CountGraceSignInAsync(_user.Id, TestContext.Current.CancellationToken);

        var result = await Status();

        result.Value.Should().Be(new TwoFactorStatus(
            false, null, 0, true, SchoolSettings.DefaultTwoFactorGraceSignIns - 1, false, 30));
    }

    [Fact]
    public async Task Status_Connected_HasNoSignInsLeftToCountAndTellsTheRecoveryCodesLeft()
    {
        _identity.EnableTwoFactor(_user.Id);

        var result = await Status();

        result.Value.Enabled.Should().BeTrue();
        result.Value.Required.Should().BeFalse();
        result.Value.GraceSignInsLeft.Should().Be(0);
        result.Value.RecoveryCodesLeft.Should().Be(10);
    }

    [Fact]
    public async Task Status_TokenRestrictedToTheSetup_SaysTheUserMustSetUp()
    {
        var result = await Status(new FakeCurrentUser { UserId = _user.Id, MustSetUpTwoFactor = true });

        result.Value.MustSetUp.Should().BeTrue();
    }
}
