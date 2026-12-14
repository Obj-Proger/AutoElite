namespace AutoElite.Domain.Tests.ValueObjects;

public class PersonalDataConsentTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ValidVersion_KeepsTheVersionAndTime()
    {
        var consent = PersonalDataConsent.Create(3, _now).Value;

        consent.PolicyVersion.Should().Be(3);
        consent.GivenAtUtc.Should().Be(_now);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_VersionBelowFirst_ReturnsVersionOutOfRange(int version)
    {
        PersonalDataConsent.Create(version, _now).Error.Should().Be(DomainErrors.PrivacyPolicy.VersionOutOfRange);
    }

    [Fact]
    public void Equals_SameVersionAndTime_AreEqual()
    {
        PersonalDataConsent.Create(1, _now).Value.Should().Be(PersonalDataConsent.Create(1, _now).Value);
        PersonalDataConsent.Create(1, _now).Value.Should().NotBe(PersonalDataConsent.Create(2, _now).Value);
    }
}
