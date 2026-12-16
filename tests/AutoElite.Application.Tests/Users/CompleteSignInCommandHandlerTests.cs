using AutoElite.Application.Settings;
using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.CompleteSignIn;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Users;

public class CompleteSignInCommandHandlerTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakeUserRoleRepository _roles = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeRefreshTokenStore _refreshTokens = new();
    private readonly FakeSignInChallenges _challenges = new();
    private readonly FakeTrustedDevices _devices = new();
    private readonly FakeSchoolSettingsRepository _settings = new()
    {
        Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value)
    };

    private readonly User _user;
    private readonly IReadOnlyList<string> _recoveryCodes;

    public CompleteSignInCommandHandlerTests()
    {
        _user = TestData.NewUser("ivan@example.com");
        _users.Seed(_user);
        _roles.Seed(_user.Id, UserRole.Manager);
        _identity.Seed(_user.Id, _user.Email);
        _identity.Activate(_user.Id, "secret-123");
        _recoveryCodes = _identity.EnableTwoFactor(_user.Id);
    }

    private Task<Result<SignInOutcome>> Handle(string challenge, string code, bool rememberDevice = false) =>
        new CompleteSignInCommandHandler(
                _users,
                _identity,
                _challenges,
                _devices,
                SignInSessions.Issuer(_roles, _refreshTokens, _identity, _settings),
                new SchoolSettingsProvider(_settings),
                TestData.Clock())
            .Handle(new CompleteSignInCommand(challenge, code, rememberDevice, "Pixel 8"), TestContext.Current.CancellationToken);

    private async Task<string> Challenge() =>
        (await _challenges.CreateAsync(_user.Id, TestData.Now, TestContext.Current.CancellationToken)).Value;

    [Fact]
    public async Task Handle_RightCodeFromTheApp_StartsASessionAndClosesTheChallenge()
    {
        var challenge = await Challenge();

        var result = await Handle(challenge, "123 456");

        result.Value.Status.Should().Be(SignInStatus.SignedIn);
        result.Value.TrustedDevice.Should().BeNull();
        _refreshTokens.Tokens[result.Value.Tokens!.RefreshToken.Value].Session.DeviceName.Should().Be("Pixel 8");
        _challenges.Challenges[challenge].Closed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_RecoveryCode_SignsInAndUsesTheCodeUp()
    {
        var code = _recoveryCodes[0];

        var first = await Handle(await Challenge(), code.ToLowerInvariant());
        var second = await Handle(await Challenge(), code);

        first.Value.Status.Should().Be(SignInStatus.SignedIn);
        second.Error.Should().Be(ApplicationErrors.Account.CodeInvalid);
        _identity.Accounts[_user.Id].RecoveryCodes.Should().HaveCount(9);
    }

    [Fact]
    public async Task Handle_RememberDevice_MarksTheDeviceForTheSchoolLifetime()
    {
        var result = await Handle(await Challenge(), FakeIdentityService.AppCode, rememberDevice: true);

        var device = result.Value.TrustedDevice!;
        device.ExpiresAtUtc.Should().Be(TestData.Now + SchoolSettings.DefaultTrustedDeviceLifetime);
        _devices.Devices[device.Value].UserId.Should().Be(_user.Id);
    }

    [Fact]
    public async Task Handle_RememberDeviceWhenTheSchoolDoesNotRememberDevices_DoesNotMarkIt()
    {
        _settings.Settings!.UpdateSignIn([UserRole.Manager], 3, TimeSpan.Zero, 5, TimeSpan.FromMinutes(15), TimeSpan.FromDays(30), 3);

        var result = await Handle(await Challenge(), FakeIdentityService.AppCode, rememberDevice: true);

        result.Value.TrustedDevice.Should().BeNull();
        _devices.Devices.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WrongCode_ReturnsCodeInvalidKeepsTheChallengeAndCountsTheFailure()
    {
        var challenge = await Challenge();

        var result = await Handle(challenge, "654321");

        result.Error.Should().Be(ApplicationErrors.Account.CodeInvalid);
        _challenges.Challenges[challenge].Closed.Should().BeFalse();
        _identity.Accounts[_user.Id].FailedSignIns.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WrongCodesUpToTheLimit_ClosesSignInAndTheChallenge()
    {
        _settings.Settings!.UpdateSignIn([UserRole.Manager], 3, TimeSpan.FromDays(30), 3, TimeSpan.FromMinutes(20), TimeSpan.FromDays(30), 3);
        var challenge = await Challenge();

        await Handle(challenge, "000000");
        await Handle(challenge, "000001");
        var result = await Handle(challenge, "000002");

        result.Value.Should().Be(SignInOutcome.LockedOut(TestData.Now + TimeSpan.FromMinutes(20)));
        _challenges.Challenges[challenge].Closed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_LockedOutUser_ReturnsLockedOutEvenWithTheRightCode()
    {
        _identity.Accounts[_user.Id].IsLockedOut = true;
        _identity.Accounts[_user.Id].LockedUntilUtc = TestData.Now.AddMinutes(3);

        var result = await Handle(await Challenge(), FakeIdentityService.AppCode);

        result.Value.Should().Be(SignInOutcome.LockedOut(TestData.Now.AddMinutes(3)));
        _refreshTokens.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_RightCodeAfterWrongOnes_ForgetsTheFailures()
    {
        var challenge = await Challenge();
        await Handle(challenge, "000000");

        await Handle(challenge, FakeIdentityService.AppCode);

        _identity.Accounts[_user.Id].FailedSignIns.Should().Be(0);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("closed")]
    [InlineData("expired")]
    public async Task Handle_ChallengeThatIsNotOpen_ReturnsSignInChallengeInvalid(string kind)
    {
        var challenge = kind switch
        {
            "closed" => await Challenge(),
            "expired" => (await _challenges.CreateAsync(_user.Id, TestData.Now - ISignInChallenges.Lifetime, TestContext.Current.CancellationToken)).Value,
            _ => "challenge-404"
        };
        if (kind == "closed")
            await _challenges.CloseAsync(challenge, TestData.Now, TestContext.Current.CancellationToken);

        var result = await Handle(challenge, FakeIdentityService.AppCode);

        result.Error.Should().Be(ApplicationErrors.Account.SignInChallengeInvalid);
    }

    [Fact]
    public async Task Handle_UserDeactivatedAfterThePassword_ReturnsUserDeactivatedAndClosesTheChallenge()
    {
        var challenge = await Challenge();
        _user.Deactivate(TestData.Now);

        var result = await Handle(challenge, FakeIdentityService.AppCode);

        result.Error.Should().Be(ApplicationErrors.Account.UserDeactivated);
        _challenges.Challenges[challenge].Closed.Should().BeTrue();
    }
}
