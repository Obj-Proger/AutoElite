using AutoElite.Application.Settings;
using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.Login;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Users;

public class LoginCommandHandlerTests
{
    private const string Password = "secret-123";

    private readonly FakeUserRepository _users = new();
    private readonly FakeUserRoleRepository _roles = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeRefreshTokenStore _refreshTokens = new();
    private readonly FakeSignInChallenges _challenges = new();
    private readonly FakeTrustedDevices _devices = new();
    private readonly FakeAccessTokenFactory _accessTokens = new();
    private readonly FakeSchoolSettingsRepository _settings = new()
    {
        Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value)
    };

    private Task<Result<SignInOutcome>> Handle(string? email, string password = Password, string? trustedDevice = null) =>
        new LoginCommandHandler(
                _users,
                _identity,
                _challenges,
                _devices,
                _roles,
                SignInSessions.Issuer(_roles, _refreshTokens, _identity, _settings, _accessTokens),
                new SchoolSettingsProvider(_settings),
                TestData.Clock())
            .Handle(new LoginCommand(email, password, "Pixel 8", trustedDevice), TestContext.Current.CancellationToken);

    private User SeedActivatedUser(params UserRole[] roles)
    {
        var user = TestData.NewUser("ivan@example.com");
        _users.Seed(user);
        _identity.Seed(user.Id, user.Email);
        _identity.Activate(user.Id, Password);
        foreach (var role in roles)
            _roles.Seed(user.Id, role);

        return user;
    }

    [Fact]
    public async Task Handle_CorrectPassword_IssuesAccessTokenWithRolesAndRefreshTokenOfANewSession()
    {
        var user = SeedActivatedUser(UserRole.Student, UserRole.TheoryInstructor);

        var result = await Handle(" Ivan@Example.com ");

        result.Value.Status.Should().Be(SignInStatus.SignedIn);
        var tokens = result.Value.Tokens!;
        tokens.AccessToken.Should().Be(
            new IssuedToken($"access:{user.Id}:Student,TheoryInstructor", TestData.Now + FakeAccessTokenFactory.Lifetime));
        tokens.RefreshToken.ExpiresAtUtc.Should().Be(TestData.Now + SchoolSettings.DefaultSessionIdleLifetime);
        var session = _refreshTokens.Tokens[tokens.RefreshToken.Value].Session;
        session.UserId.Should().Be(user.Id);
        session.DeviceName.Should().Be("Pixel 8");
        session.Address.Should().Be("203.0.113.7");
        _accessTokens.Grants.Single().Should().Be(new AccessGrant(session.SessionId));
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsInvalidCredentialsAndCountsTheFailure()
    {
        var user = SeedActivatedUser();

        var result = await Handle("ivan@example.com", "wrong-123");

        result.Error.Should().Be(ApplicationErrors.Account.InvalidCredentials);
        _refreshTokens.Tokens.Should().BeEmpty();
        _identity.Accounts[user.Id].FailedSignIns.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WrongPasswordUpToTheLimit_ClosesSignInAndSaysUntilWhen()
    {
        var user = SeedActivatedUser();
        _settings.Settings!.UpdateSignIn([UserRole.Manager], 3, TimeSpan.FromDays(30), 3, TimeSpan.FromMinutes(10), TimeSpan.FromDays(30), 3);

        await Handle("ivan@example.com", "wrong-123");
        await Handle("ivan@example.com", "wrong-123");
        var result = await Handle("ivan@example.com", "wrong-123");

        result.Value.Status.Should().Be(SignInStatus.LockedOut);
        result.Value.LockedUntilUtc.Should().Be(TestData.Now + TimeSpan.FromMinutes(10));
        _identity.Accounts[user.Id].IsLockedOut.Should().BeTrue();
    }

    [Theory]
    [InlineData("nobody@example.com")]
    [InlineData("not-an-email")]
    public async Task Handle_UnknownOrMalformedEmail_ReturnsInvalidCredentials(string email)
    {
        SeedActivatedUser();

        var result = await Handle(email);

        result.Error.Should().Be(ApplicationErrors.Account.InvalidCredentials);
    }

    [Fact]
    public async Task Handle_InvitationNotAccepted_ReturnsInvalidCredentials()
    {
        var user = TestData.NewUser("ivan@example.com");
        _users.Seed(user);
        _identity.Seed(user.Id, user.Email);

        var result = await Handle("ivan@example.com");

        result.Error.Should().Be(ApplicationErrors.Account.InvalidCredentials);
    }

    [Fact]
    public async Task Handle_LockedOutAccount_ReturnsLockedOutWithTheTime()
    {
        var user = SeedActivatedUser();
        _identity.Accounts[user.Id].IsLockedOut = true;
        _identity.Accounts[user.Id].LockedUntilUtc = TestData.Now.AddMinutes(7);

        var result = await Handle("ivan@example.com");

        result.Value.Should().Be(SignInOutcome.LockedOut(TestData.Now.AddMinutes(7)));
    }

    [Fact]
    public async Task Handle_EmailNotConfirmed_ReturnsEmailNotConfirmed()
    {
        var user = SeedActivatedUser();
        _identity.Accounts[user.Id].EmailConfirmed = false;

        var result = await Handle("ivan@example.com");

        result.Error.Should().Be(ApplicationErrors.Account.EmailNotConfirmed);
    }

    [Fact]
    public async Task Handle_DeactivatedUserWithCorrectPassword_ReturnsUserDeactivated()
    {
        var user = SeedActivatedUser();
        user.Deactivate(TestData.Now);

        var result = await Handle("ivan@example.com");

        result.Error.Should().Be(ApplicationErrors.Account.UserDeactivated);
        _refreshTokens.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_DeactivatedUserWithWrongPassword_ReturnsInvalidCredentials()
    {
        var user = SeedActivatedUser();
        user.Deactivate(TestData.Now);

        var result = await Handle("ivan@example.com", "wrong-123");

        result.Error.Should().Be(ApplicationErrors.Account.InvalidCredentials);
    }

    [Fact]
    public async Task Handle_UserWhoSignsInWithACode_GetsAChallengeInsteadOfASession()
    {
        var user = SeedActivatedUser(UserRole.Student);
        _identity.EnableTwoFactor(user.Id);

        var result = await Handle("ivan@example.com");

        result.Value.Status.Should().Be(SignInStatus.CodeRequired);
        result.Value.Tokens.Should().BeNull();
        result.Value.TrustedDeviceDays.Should().Be((int)SchoolSettings.DefaultTrustedDeviceLifetime.TotalDays);
        _challenges.Challenges[result.Value.Challenge!.Value].UserId.Should().Be(user.Id);
        _refreshTokens.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_UserWhoSignsInWithACodeOnAMarkedDevice_IsSignedInWithoutTheCode()
    {
        var user = SeedActivatedUser(UserRole.Student);
        _identity.EnableTwoFactor(user.Id);
        var device = await _devices.TrustAsync(
            user.Id, "Pixel 8", TestData.Now.AddDays(-1), TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        var result = await Handle("ivan@example.com", trustedDevice: device.Value);

        result.Value.Status.Should().Be(SignInStatus.SignedIn);
    }

    [Fact]
    public async Task Handle_MarkedDeviceOfAnotherUser_StillAsksForTheCode()
    {
        var user = SeedActivatedUser(UserRole.Student);
        _identity.EnableTwoFactor(user.Id);
        var device = await _devices.TrustAsync(
            Guid.CreateVersion7(), null, TestData.Now, TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        var result = await Handle("ivan@example.com", trustedDevice: device.Value);

        result.Value.Status.Should().Be(SignInStatus.CodeRequired);
    }

    [Fact]
    public async Task Handle_CodeRequiredButNotConnected_CountsTheSignInsWithoutItAndThenRestrictsTheToken()
    {
        var user = SeedActivatedUser(UserRole.Manager);

        for (var signIn = 1; signIn <= SchoolSettings.DefaultTwoFactorGraceSignIns; signIn++)
            (await Handle("ivan@example.com")).Value.Status.Should().Be(SignInStatus.SignedIn);

        var restricted = await Handle("ivan@example.com");

        restricted.Value.Status.Should().Be(SignInStatus.SignedIn);
        _accessTokens.Grants.Select(grant => grant.MustSetUpTwoFactor).Should()
            .Equal(Enumerable.Repeat(false, SchoolSettings.DefaultTwoFactorGraceSignIns).Append(true));
    }

    [Fact]
    public async Task Handle_CodeNotRequired_DoesNotCountTheSignIn()
    {
        var user = SeedActivatedUser(UserRole.Student);

        await Handle("ivan@example.com");

        _identity.Accounts[user.Id].GraceSignInsUsed.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Administrator_AlwaysNeedsTheCode()
    {
        _settings.Settings!.UpdateSignIn([], 0, TimeSpan.FromDays(30), 5, TimeSpan.FromMinutes(15), TimeSpan.FromDays(30), 3);
        SeedActivatedUser(UserRole.Administrator);

        await Handle("ivan@example.com");

        _accessTokens.Grants.Single().MustSetUpTwoFactor.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_RightPasswordAfterWrongOnes_ForgetsTheFailures()
    {
        var user = SeedActivatedUser();
        await Handle("ivan@example.com", "wrong-123");

        await Handle("ivan@example.com");

        _identity.Accounts[user.Id].FailedSignIns.Should().Be(0);
    }

    [Fact]
    public async Task Handle_RightPasswordOfAUserWhoSignsInWithACode_KeepsTheFailuresForTheCodeStep()
    {
        var user = SeedActivatedUser();
        _identity.EnableTwoFactor(user.Id);
        await Handle("ivan@example.com", "wrong-123");

        await Handle("ivan@example.com");

        _identity.Accounts[user.Id].FailedSignIns.Should().Be(1);
    }
}
