using AutoElite.Application.Settings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.SignatureAgreements.AcceptSignatureAgreement;
using AutoElite.Application.SignatureAgreements.GetDefaultSignatureAgreement;
using AutoElite.Application.SignatureAgreements.GetSignatureAgreement;
using AutoElite.Application.SignatureAgreements.PublishSignatureAgreement;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.SignatureAgreements;

public class SignatureAgreementHandlerTests
{
    private readonly FakeSignatureAgreementRepository _agreements = new();
    private readonly FakeCurrentUser _caller = FakeCurrentUser.SignedIn(UserRole.Student);

    private Task<Result<int>> Publish(string text) =>
        new PublishSignatureAgreementCommandHandler(_agreements, TestData.Clock())
            .Handle(new PublishSignatureAgreementCommand(text), TestContext.Current.CancellationToken);

    private Task<Result> Accept(int edition) =>
        new AcceptSignatureAgreementCommandHandler(_agreements, _caller, new FakeClientContext(), TestData.Clock())
            .Handle(new AcceptSignatureAgreementCommand(edition), TestContext.Current.CancellationToken);

    private Task<Result<MySignatureAgreement>> GetMine() =>
        new GetSignatureAgreementQueryHandler(_agreements, _caller)
            .Handle(new GetSignatureAgreementQuery(), TestContext.Current.CancellationToken);

    private SignatureAgreementStatuses Statuses => new(_agreements);

    [Fact]
    public async Task Publish_NumbersTheEditionsFromOne()
    {
        var first = await Publish("First");
        var second = await Publish("Second");

        first.Value.Should().Be(1);
        second.Value.Should().Be(2);
        _agreements.Agreements.Select(agreement => agreement.Text).Should().Equal("First", "Second");
    }

    [Fact]
    public async Task Publish_EmptyText_ReturnsTextEmpty()
    {
        var result = await Publish("  ");

        result.Error.Should().Be(DomainErrors.SignatureAgreement.TextEmpty);
        _agreements.Agreements.Should().BeEmpty();
    }

    [Fact]
    public async Task Accept_CurrentEdition_RecordsTheTimeAddressAndDevice()
    {
        await Publish("Text");

        var result = await Accept(1);

        result.IsSuccess.Should().BeTrue();
        var acceptance = _agreements.Acceptances.Single();
        acceptance.UserId.Should().Be(_caller.UserId!.Value);
        acceptance.Edition.Should().Be(1);
        acceptance.AcceptedAtUtc.Should().Be(TestData.Now);
        acceptance.Address.Should().Be("203.0.113.7");
        acceptance.DeviceName.Should().Be("Chrome · Windows");
    }

    [Fact]
    public async Task Accept_Twice_RecordsOnce()
    {
        await Publish("Text");

        await Accept(1);
        var again = await Accept(1);

        again.IsSuccess.Should().BeTrue();
        _agreements.Acceptances.Should().ContainSingle();
    }

    [Fact]
    public async Task Accept_EditionThatIsNoLongerInForce_ReturnsEditionOutdated()
    {
        await Publish("Old");
        await Publish("New");

        var result = await Accept(1);

        result.Error.Should().Be(ApplicationErrors.SignatureAgreement.EditionOutdated);
    }

    [Fact]
    public async Task Accept_NothingPublished_ReturnsNotFound()
    {
        var result = await Accept(1);

        result.Error.Should().Be(ApplicationErrors.NotFound<SignatureAgreement>());
    }

    [Fact]
    public async Task GetMine_TellsWhenTheUserAcceptedTheEditionInForce()
    {
        await Publish("Text");
        (await GetMine()).Value.AcceptedAtUtc.Should().BeNull();

        await Accept(1);

        (await GetMine()).Value.Should().Be(new MySignatureAgreement(1, "Text", TestData.Now, TestData.Now));
    }

    [Fact]
    public async Task GetMine_AfterANewEdition_ForgetsTheOldAcceptance()
    {
        await Publish("Old");
        await Accept(1);
        await Publish("New");

        var result = await GetMine();

        result.Value.Edition.Should().Be(2);
        result.Value.AcceptedAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task Statuses_FollowTheEditions()
    {
        var userId = _caller.UserId!.Value;
        (await Statuses.GetEditionToAcceptAsync(userId, TestContext.Current.CancellationToken)).Should().BeNull();

        await Publish("Old");
        (await Statuses.GetEditionToAcceptAsync(userId, TestContext.Current.CancellationToken)).Should().Be(1);
        (await Statuses.GetAsync(userId, TestContext.Current.CancellationToken)).Should().BeNull();

        await Accept(1);
        (await Statuses.GetEditionToAcceptAsync(userId, TestContext.Current.CancellationToken)).Should().BeNull();
        (await Statuses.GetAsync(userId, TestContext.Current.CancellationToken)).Should().Be(new SignatureAgreementStatus(1, TestData.Now, true));

        await Publish("New");
        (await Statuses.GetEditionToAcceptAsync(userId, TestContext.Current.CancellationToken)).Should().Be(2);
        (await Statuses.GetAsync(userId, TestContext.Current.CancellationToken)).Should().Be(new SignatureAgreementStatus(1, TestData.Now, false));
    }

    [Theory]
    [InlineData(Language.Russian, "Соглашение")]
    [InlineData(Language.English, "Agreement")]
    public async Task GetDefault_GivesTheTextInTheCallersLanguageWithTheSchoolName(Language language, string word)
    {
        var users = new FakeUserRepository();
        var administrator = TestData.NewUser("admin@example.com");
        administrator.ChangeLanguage(language);
        users.Seed(administrator);
        var caller = new FakeCurrentUser { UserId = administrator.Id, Roles = new HashSet<UserRole> { UserRole.Administrator } };

        var result = await new GetDefaultSignatureAgreementQueryHandler(
                new SchoolSettingsProvider(new FakeSchoolSettingsRepository()), users, caller)
            .Handle(new GetDefaultSignatureAgreementQuery(), TestContext.Current.CancellationToken);

        result.Value.Should().Contain(word).And.Contain(SchoolSettings.DefaultName).And.NotContain("{0}");
    }
}
