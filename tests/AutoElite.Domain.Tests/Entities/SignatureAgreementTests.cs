namespace AutoElite.Domain.Tests.Entities;

public class SignatureAgreementTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Publish_First_IsEditionOneWithTheTrimmedText()
    {
        var agreement = SignatureAgreement.Publish(null, "  Agreement  ", _now).Value;

        agreement.Id.Should().NotBe(Guid.Empty);
        agreement.Edition.Should().Be(SignatureAgreement.FirstEdition);
        agreement.Text.Should().Be("Agreement");
        agreement.PublishedAtUtc.Should().Be(_now);
    }

    [Fact]
    public void Publish_AfterCurrent_IsTheNextEdition()
    {
        var current = SignatureAgreement.Publish(null, "First", _now).Value;

        var next = SignatureAgreement.Publish(current, "Second", _now.AddDays(1)).Value;

        next.Edition.Should().Be(2);
        next.Id.Should().NotBe(current.Id);
    }

    [Fact]
    public void Publish_InvalidText_ReturnsItsError()
    {
        SignatureAgreement.Publish(null, " ", _now).Error.Should().Be(DomainErrors.SignatureAgreement.TextEmpty);
        SignatureAgreement.Publish(null, new string('a', SignatureAgreement.MaxTextLength + 1), _now).Error
            .Should().Be(DomainErrors.SignatureAgreement.TextTooLong);
    }

    [Fact]
    public void Record_KeepsTheEditionTheUserAccepted()
    {
        var agreement = SignatureAgreement.Publish(null, "Text", _now).Value;
        var userId = Guid.CreateVersion7();

        var acceptance = SignatureAgreementAcceptance.Record(userId, agreement, _now.AddHours(1), "203.0.113.7", "Chrome · Windows");

        acceptance.UserId.Should().Be(userId);
        acceptance.AgreementId.Should().Be(agreement.Id);
        acceptance.Edition.Should().Be(1);
        acceptance.AcceptedAtUtc.Should().Be(_now.AddHours(1));
        acceptance.Address.Should().Be("203.0.113.7");
        acceptance.DeviceName.Should().Be("Chrome · Windows");
    }
}
