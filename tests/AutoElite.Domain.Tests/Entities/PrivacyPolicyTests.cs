namespace AutoElite.Domain.Tests.Entities;

public class PrivacyPolicyTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _later = new(2026, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Publish_First_IsVersionOneWithTheTrimmedText()
    {
        var result = PrivacyPolicy.Publish(null, "  Policy text  ", _now);

        var policy = result.Value;
        policy.Id.Should().NotBe(Guid.Empty);
        policy.Version.Should().Be(PrivacyPolicyVersions.First);
        policy.Text.Should().Be("Policy text");
        policy.PublishedAtUtc.Should().Be(_now);
    }

    [Fact]
    public void Publish_AfterCurrent_IsTheNextVersion()
    {
        var current = PrivacyPolicy.Publish(null, "First text", _now).Value;

        var next = PrivacyPolicy.Publish(current, "Second text", _later).Value;

        next.Version.Should().Be(current.Version + 1);
        next.PublishedAtUtc.Should().Be(_later);
        current.Text.Should().Be("First text");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Publish_EmptyText_ReturnsTextEmpty(string? text)
    {
        PrivacyPolicy.Publish(null, text, _now).Error.Should().Be(DomainErrors.PrivacyPolicy.TextEmpty);
    }

    [Fact]
    public void Publish_TooLongText_ReturnsTextTooLong()
    {
        var text = new string('a', PrivacyPolicy.MaxTextLength + 1);

        PrivacyPolicy.Publish(null, text, _now).Error.Should().Be(DomainErrors.PrivacyPolicy.TextTooLong);
    }
}
