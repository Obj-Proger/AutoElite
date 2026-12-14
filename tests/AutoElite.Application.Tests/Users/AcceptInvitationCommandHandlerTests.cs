using AutoElite.Application.Users.AcceptInvitation;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.Users;

public class AcceptInvitationCommandHandlerTests
{
    private const string Password = "secret-123";

    private readonly FakeUserRepository _users = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakePrivacyPolicyRepository _policies = new();

    private Task<Result> Handle(Guid userId, string token, int? consentedPolicyVersion = null) =>
        new AcceptInvitationCommandHandler(_users, _identity, _policies, TestData.Clock())
            .Handle(new AcceptInvitationCommand(userId, token, Password, consentedPolicyVersion), TestContext.Current.CancellationToken);

    private async Task<(User User, string Token)> SeedInvitedUserAsync()
    {
        var user = TestData.NewUser();
        _users.Seed(user);
        _identity.Seed(user.Id, user.Email);
        var token = await _identity.GenerateInvitationTokenAsync(user.Id, TestContext.Current.CancellationToken);

        return (user, token);
    }

    [Fact]
    public async Task Handle_ValidToken_SetsPasswordAndConfirmsEmail()
    {
        var (user, token) = await SeedInvitedUserAsync();

        var result = await Handle(user.Id, token);

        result.IsSuccess.Should().BeTrue();
        _identity.Accounts[user.Id].Password.Should().Be(Password);
        _identity.Accounts[user.Id].EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WrongToken_ReturnsInvitationInvalidAndSetsNoPassword()
    {
        var (user, _) = await SeedInvitedUserAsync();

        var result = await Handle(user.Id, "forged");

        result.Error.Should().Be(ApplicationErrors.Account.InvitationInvalid);
        _identity.Accounts[user.Id].Password.Should().BeNull();
    }

    [Fact]
    public async Task Handle_UnknownUser_ReturnsInvitationInvalid()
    {
        var result = await Handle(Guid.CreateVersion7(), "invitation-1");

        result.Error.Should().Be(ApplicationErrors.Account.InvitationInvalid);
    }

    [Fact]
    public async Task Handle_DeactivatedUser_ReturnsInvitationInvalid()
    {
        var (user, token) = await SeedInvitedUserAsync();
        user.Deactivate(TestData.Now);

        var result = await Handle(user.Id, token);

        result.Error.Should().Be(ApplicationErrors.Account.InvitationInvalid);
        _identity.Accounts[user.Id].Password.Should().BeNull();
    }

    [Fact]
    public async Task Handle_InvitationAlreadyAccepted_ReturnsAlreadyActivated()
    {
        var (user, token) = await SeedInvitedUserAsync();
        await Handle(user.Id, token);

        var result = await Handle(user.Id, token);

        result.Error.Should().Be(ApplicationErrors.Account.AlreadyActivated);
    }

    [Fact]
    public async Task Handle_NoPolicyPublished_AcceptsWithoutConsent()
    {
        var (user, token) = await SeedInvitedUserAsync();

        var result = await Handle(user.Id, token);

        result.IsSuccess.Should().BeTrue();
        user.Consent.Should().BeNull();
    }

    [Fact]
    public async Task Handle_PolicyPublishedAndConsentToIt_RecordsTheConsent()
    {
        var (user, token) = await SeedInvitedUserAsync();
        var policy = _policies.Publish();

        var result = await Handle(user.Id, token, policy.Version);

        result.IsSuccess.Should().BeTrue();
        user.Consent!.PolicyVersion.Should().Be(policy.Version);
        user.Consent.GivenAtUtc.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task Handle_PolicyPublishedButNoConsent_ReturnsConsentRequiredAndKeepsTheLink()
    {
        var (user, token) = await SeedInvitedUserAsync();
        _policies.Publish();

        var result = await Handle(user.Id, token);

        result.Error.Should().Be(ApplicationErrors.PrivacyPolicy.ConsentRequired);
        _identity.Accounts[user.Id].Password.Should().BeNull();
        user.Consent.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ConsentToAnEarlierVersion_ReturnsConsentOutdated()
    {
        var (user, token) = await SeedInvitedUserAsync();
        var first = _policies.Publish();
        _policies.Publish("Second text");

        var result = await Handle(user.Id, token, first.Version);

        result.Error.Should().Be(ApplicationErrors.PrivacyPolicy.ConsentOutdated);
        _identity.Accounts[user.Id].Password.Should().BeNull();
    }
}
