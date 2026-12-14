using AutoElite.Application.PrivacyPolicies.GetPrivacyPolicy;
using AutoElite.Application.PrivacyPolicies.PublishPrivacyPolicy;

namespace AutoElite.Application.Tests.PrivacyPolicies;

public class PrivacyPolicyHandlerTests
{
    private readonly FakePrivacyPolicyRepository _policies = new();

    private Task<Result<int>> Publish(string? text) =>
        new PublishPrivacyPolicyCommandHandler(_policies, TestData.Clock())
            .Handle(new PublishPrivacyPolicyCommand(text), TestContext.Current.CancellationToken);

    private Task<Result<AutoElite.Application.PrivacyPolicies.PrivacyPolicyDetails>> Get() =>
        new GetPrivacyPolicyQueryHandler(_policies).Handle(new GetPrivacyPolicyQuery(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Publish_First_GetsVersionOne()
    {
        var result = await Publish("First text");

        result.Value.Should().Be(1);
        _policies.Policies.Should().ContainSingle().Which.PublishedAtUtc.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task Publish_Again_GetsTheNextVersionAndKeepsTheEarlierOne()
    {
        await Publish("First text");

        var result = await Publish("Second text");

        result.Value.Should().Be(2);
        _policies.Policies.Select(policy => policy.Text).Should().Equal("First text", "Second text");
    }

    [Fact]
    public async Task Publish_EmptyText_ReturnsTextEmptyAndAddsNothing()
    {
        var result = await Publish("  ");

        result.Error.Should().Be(DomainErrors.PrivacyPolicy.TextEmpty);
        _policies.Policies.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_Published_ReturnsTheCurrentVersion()
    {
        await Publish("First text");
        await Publish("Second text");

        var result = await Get();

        result.Value.Version.Should().Be(2);
        result.Value.Text.Should().Be("Second text");
        result.Value.PublishedAtUtc.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task Get_NothingPublished_ReturnsNotFound()
    {
        var result = await Get();

        result.Error.Code.Should().Be("PrivacyPolicy.NotFound");
    }
}
